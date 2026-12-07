namespace SurveyBasket.API.Services.Interfaces;

public interface IRoleService
{
    public Task<IEnumerable<RoleResponse>> GetAllAsync(bool? includeDisabled = false, CancellationToken cancellationToken = default);
    public Task<Result<RoleDetailsResponse>> GetDetailsAsync(string id);
    public Task<Result<RoleDetailsResponse>> AddAsync(RoleRequest request, CancellationToken cancellationToken = default);
    public Task<Result> UpdateAsync(string id, RoleRequest request, CancellationToken cancellationToken = default);
    public Task<Result> ToggleStatusAsync(string id);
}