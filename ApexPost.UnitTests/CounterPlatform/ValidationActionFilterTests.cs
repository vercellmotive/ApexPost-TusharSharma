using ApexPost.Web.Attributes;
using ApexPost.Web.Filters;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;

namespace ApexPost.UnitTests.CounterPlatform;

/// <summary>
/// The global filter that checks ModelState.IsValid before every MVC action of the counter web app. SonarQube's S6967
/// ("ModelState.IsValid should be checked in controller actions") looks inside each action only, so it flags the 15
/// actions this filter protects; QUALITY-REPORT.md records them as false positives on the strength of these tests and
/// <c>WebWorkflowIntegrationTests.MvcOptions_EveryController_RunsTheValidationFilter</c>.
/// </summary>
public sealed class ValidationActionFilterTests
{
    private sealed class FormModel
    {
        public string? Name { get; set; }
    }

    private static ActionExecutingContext Context(bool valid, params object[] endpointMetadata)
    {
        var actionContext = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor { EndpointMetadata = endpointMetadata });
        if (!valid)
        {
            actionContext.ModelState.AddModelError("Name", "Enter a name.");
        }

        return new ActionExecutingContext(actionContext, [], new Dictionary<string, object?> { ["model"] = new FormModel() }, controller: new object());
    }

    [Fact]
    public async Task Filter_ValidModel_RunsTheAction()
    {
        // Arrange
        var context = Context(valid: true);
        var ran = false;

        // Act
        await new ValidationActionFilter().OnActionExecutionAsync(context, () =>
        {
            ran = true;
            return Task.FromResult<ActionExecutedContext>(null!);
        });

        // Assert
        Assert.True(ran);
        Assert.Null(context.Result);
    }

    [Fact]
    public async Task Filter_InvalidModel_StopsBeforeTheActionWith400AndTheFieldErrors()
    {
        // Arrange
        var context = Context(valid: false);
        var ran = false;

        // Act
        await new ValidationActionFilter().OnActionExecutionAsync(context, () =>
        {
            ran = true;
            return Task.FromResult<ActionExecutedContext>(null!);
        });

        // Assert
        Assert.False(ran);
        var result = Assert.IsType<BadRequestObjectResult>(context.Result);
        var problem = Assert.IsType<ValidationProblemDetails>(result.Value);
        Assert.Equal(["Enter a name."], problem.Errors["Name"]);
    }

    [Fact]
    public async Task Filter_InvalidModelOnARedisplayActionOutsideAController_StillStopsWith400()
    {
        // The redisplay path needs an MVC Controller; anything else falls back to 400 rather than running.
        // Arrange
        var context = Context(false, new RedisplayOnInvalidAttribute("Form"));
        var ran = false;

        // Act
        await new ValidationActionFilter().OnActionExecutionAsync(context, () =>
        {
            ran = true;
            return Task.FromResult<ActionExecutedContext>(null!);
        });

        // Assert
        Assert.False(ran);
        Assert.IsType<BadRequestObjectResult>(context.Result);
    }
}
