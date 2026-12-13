using Calculations.Api.Common.Endpoints;

namespace Calculations.Api.Features.Projects;

/// <summary>/api/projects - a person picks the code (PRJ-A); only the name can change.</summary>
internal sealed class ProjectsEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("").WithTags("Projects");
        GetProjects.Map(group);
        GetProject.Map(group);
        CreateProject.Map(group);
        RenameProject.Map(group);
        DeleteProject.Map(group);
    }
}
