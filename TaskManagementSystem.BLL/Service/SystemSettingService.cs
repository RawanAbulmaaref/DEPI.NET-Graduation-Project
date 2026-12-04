using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Service;

public class SystemSettingService : ISystemSettingService
{
    private readonly IUnitOfWork _uow;

    public SystemSettingService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<IReadOnlyList<SystemSettingDto>> GetAllAsync()
        => await _uow.Repository<SystemSetting>().Query(asNoTracking: true)
            .OrderBy(s => s.Name)
            .Select(s => new SystemSettingDto
            {
                Id = s.Id,
                Name = s.Name,
                Value = s.Value,
                Description = s.Description,
                LastModifiedAt = s.LastModifiedAt
            })
            .ToListAsync();

    public async Task<ServiceResult> SaveAsync(string name, string value, string? description)
    {
        name = (name ?? string.Empty).Trim();
        value = (value ?? string.Empty).Trim();
        description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();

        if (name.Length == 0) return ServiceResult.Fail("Setting name is required.", "Name");
        if (name.Length > 100) return ServiceResult.Fail("Name can be up to 100 characters.", "Name");
        if (description is { Length: > 300 }) return ServiceResult.Fail("Description can be up to 300 characters.", "Description");
        if (value.Length > 2000) return ServiceResult.Fail("Value can be up to 2000 characters.", "Value");

        var repo = _uow.Repository<SystemSetting>();
        var setting = await repo.FirstOrDefaultAsync(s => s.Name == name);

        if (setting == null)
        {
            await repo.AddAsync(new SystemSetting
            {
                Name = name,
                Value = value,
                Description = description,
                LastModifiedAt = DateTime.UtcNow
            });
        }
        else
        {
            setting.Value = value;
            setting.Description = description;
            setting.LastModifiedAt = DateTime.UtcNow;
            repo.Update(setting);
        }

        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var repo = _uow.Repository<SystemSetting>();
        var setting = await repo.GetByIdAsync(id);
        if (setting == null) return ServiceResult.Fail("Setting not found.");

        repo.Remove(setting);
        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}
