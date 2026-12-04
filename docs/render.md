# Render: demo и production

Публикуется API и Blazor UI в web-only режиме. Windows exchange utility не запускается.

Созданные сервисы в `My Workspace`:

| Окружение | URL | Render service ID |
| --- | --- | --- |
| demo | https://aiagents01-demo-kehp.onrender.com/admin | `srv-dc9h58u1egvs7393s7m0` |
| production | https://aiagents01-production-cnv9.onrender.com/admin | `srv-dc9h5au1egvs7393sim0` |

## Порядок доставки

1. Каждый PR запускает `CI / Tests (Windows)`: полный .NET suite, пять браузерных e2e и Python-проверки доставки. Ruleset `main-ci` требует успешный `Tests (Windows)` перед merge.
2. Push/merge в `main` снова запускает CI. После успешного завершения workflow `Deploy Render` автоматически публикует проверенный SHA в `demo`.
3. После статуса Render `live` и успешного `/health/ready` job production ожидает **Review deployments → production → Approve and deploy** в GitHub Actions.
4. Production получает тот же SHA. Если за время ожидания `main` изменился, старый job завершается ошибкой: подтвердите run нового коммита.

PR, fork, неуспешный CI и CI другой ветки не запускают доставку. Скрипт проверяет наличие required reviewers у `production` перед вызовом Render API. Очереди demo и production независимы: ожидание production approval не мешает новым CI и demo deploy.

## Первичная настройка Render

Сначала объедините конфигурацию с `main` через PR и дождитесь успешного CI. До завершения настройки repository variables включения отсутствуют, поэтому deploy jobs пропускаются.

1. Создайте demo Blueprint из этого репозитория, ветки `main`, файла `render.yaml`.
2. В Blueprint Settings установите **Auto Sync = No**, а в service Settings проверьте **Auto-Deploy = Off**. Обновления должны запускаться только GitHub Actions. Автоматический Blueprint sync тоже может вызвать deploy, поэтому одного `autoDeployTrigger: off` недостаточно.
3. Render создаёт первый deploy при создании сервиса. Production создавайте отдельно, только после ручного подтверждения первоначальной публикации, используя Blueprint path `deploy/render.production.yaml`. Для production также установите **Auto Sync = No / Auto-Deploy = Off**. Не синхронизируйте production Blueprint автоматически.
4. Оба файла используют Dockerfile в корне, порт `5080`, `/health/ready`, регион Frankfurt и Free plan. Они не заказывают платные ресурсы. Имена могут получить суффикс, поэтому используйте фактические URL из Render.
5. `AdminApi__ApiKey` генерируется Render отдельно для каждого сервиса. Для входа в `/admin` получите ключ в Render Environment; не сохраняйте его в Git или Actions logs. Этот ключ отличается от Render API key для доставки.

Render Free имеет общий лимит часов workspace, засыпает при простое, использует временную файловую систему и не гарантирует постоянную доступность. Два сервиса делят квоту. Для production с требованиями к доступности отдельно выберите подходящий платный plan; изменение тарифа не является частью конфигурации. Blazor-сессии находятся в памяти: после рестарта/deploy требуется переподключение. Используется один instance.

## GitHub Environments и secrets

Создайте `demo` и `production` в **Settings → Environments**. Разрешите deploy только ветке `main` в обоих окружениях.

У `production` обязательны **Required reviewers: Avner919** и выключенный **Allow administrators to bypass configured protection rules**. `Prevent self-review` оставлен выключенным, чтобы владелец мог подтвердить собственный workflow. Само имя `production` в YAML не создаёт ручное подтверждение — правило настраивается на сервере GitHub.

В каждом окружении задайте:

| Тип | Имя | Значение |
| --- | --- | --- |
| Environment secret | `RENDER_API_KEY` | Scoped Render API key с разрешением **Deploys: Read**, без Run и без доступа к settings/secrets |
| Environment secret | `RENDER_DEPLOY_HOOK` | Полный секретный Deploy Hook URL из Settings именно этого сервиса, без добавленного `ref` |
| Environment variable | `RENDER_SERVICE_ID` | ID именно этого сервиса, вида `srv-…` |
| Environment variable | `RENDER_URL` | Его фактический HTTPS URL `https://….onrender.com`, без пути |

Read-only API key читает статусы deploy в выбранном Render workspace и не может публиковать код. Запуск выполняется отдельным service-specific hook с `ref=<проверенный SHA>`: demo hook не запускает production. Production hook хранится только в защищённом GitHub Environment `production`, не в repository secrets и не в окружении demo. Не выдавайте demo job workspace-wide **Deploys: Run** key: такой ключ позволил бы обойти production approval.

После проверки demo добавьте repository variable `RENDER_DEPLOY_ENABLED=true`. Только после первоначального ручного provisioning production, проверки reviewers и добавления production secrets/variables задайте `RENDER_PRODUCTION_ENABLED=true`. Пока второй флаг отсутствует, production job пропускается.

Для первого запуска доставки после настройки используйте **Actions → CI → Run workflow → main**. Ручной запуск тоже выполняет весь CI перед demo и production approval; workflow доставки напрямую не запускается.

## Проверка и восстановление

- `/health/live` — процесс отвечает; `/health/ready` — готовность; `/admin` — UI; `/` — Swagger; `/metrics` — Prometheus.
- Workflow ожидает конкретный Render deploy ID, проверяет его commit SHA и readiness. `build_failed`, `update_failed`, отмена, неверный SHA и timeout делают job красным. POST не повторяется автоматически, чтобы при сетевой неопределённости не создавать дубликаты deploy.
- Таймаут ожидания — 25 минут. Ошибка GitHub job или его отмена не отменяет уже запущенный Render deploy. Перед повтором проверьте Render Events и завершите/отмените предыдущий deploy при необходимости.
- При ошибке сборки/health gate Render обычно сохраняет предыдущую успешную версию; не полагайтесь на это после уже успешного переключения. Для исправления объедините revert/fix в `main`, дождитесь CI и подтвердите production снова. Emergency rollback в Render Dashboard — отдельное ручное действие.
- Kubernetes Prometheus/Grafana из `deploy/monitoring` этой конфигурацией не публикуются. Метрики приложения доступны по `/metrics`; Render dashboard также показывает состояние сервиса.

Локальная проверка:

```powershell
python -m unittest discover -s scripts/tests -v
dotnet test AIPractice1.slnx
```

Текущий проект и Docker image используют .NET 8. Переход на поддерживаемую версию runtime следует выполнить отдельно перед эксплуатацией production.

Официальные источники: [Blueprint specification](https://render.com/docs/blueprint-spec), [Render deployments](https://render.com/docs/deploys), [API permissions](https://render.com/docs/api-keys), [GitHub deployment approvals](https://docs.github.com/en/actions/how-tos/deploy/configure-and-manage-deployments/review-deployments).
