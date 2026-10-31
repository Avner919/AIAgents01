using Exchange.Api.Contracts;
using Exchange.Api.Services;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Exchange.Api.Controllers
{
    [ApiController]
    [Authorize]
    [Route("admin/exchanges")]
    public sealed class ExchangeController(UtilityLaunchPreparation preparation, IUtilityProcessLauncher launcher) : ControllerBase
    {
        [HttpPost]
        [ProducesResponseType(typeof(LaunchResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
        public ActionResult<LaunchResponse> Launch([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LaunchRequest? request)
        {
            if (!string.IsNullOrWhiteSpace(request?.ExchangeProcessFileName))
            {
                return BadRequest(ApiProblem.Create(400, "unsupported_client_override"));
            }
            var snapshot = preparation.Prepare();
            var pid = launcher.Start(snapshot);
            var s = snapshot.Settings;
            return Ok(new LaunchResponse(pid, new LaunchDefaults(s.ClientFileName, s.ClientExecutablePath,
                s.ClientWorkingDirectory, s.InputDirectory, s.OutputDirectory, s.TimeoutMilliseconds)));
        }
    }
}