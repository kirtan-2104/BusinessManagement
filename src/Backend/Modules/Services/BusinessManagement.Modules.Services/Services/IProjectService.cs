using BusinessManagement.Modules.Services.DTOs;
using BusinessManagement.Modules.Services.Entities;

namespace BusinessManagement.Modules.Services.Services;

public interface IProjectService
{
    Task<List<ProjectDto>> GetProjectsAsync(ProjectType? type = null, ProjectStatus? status = null, CancellationToken cancellationToken = default);
    Task<ProjectDto?> GetProjectByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ProjectDto> CreateProjectAsync(CreateProjectRequest request, CancellationToken cancellationToken = default);
    Task<ProjectMilestoneDto> AddMilestoneAsync(Guid projectId, CreateMilestoneRequest request, CancellationToken cancellationToken = default);
    Task<ProjectDto> UpdateProjectStatusAsync(Guid projectId, ProjectStatus newStatus, CancellationToken cancellationToken = default);
    Task<ProjectProfitabilityDto> GetProfitabilityAsync(Guid projectId, CancellationToken cancellationToken = default);
}
