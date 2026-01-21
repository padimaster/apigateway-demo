using ApiEmployee.Models.DTOs;

namespace ApiEmployee.Services;

public interface IEmployeeService
{
    Task<IEnumerable<EmployeeResponseDto>> GetAllEmployeesAsync();
    Task<EmployeeResponseDto?> GetEmployeeByIdAsync(int id);
    Task<EmployeeResponseDto> CreateEmployeeAsync(EmployeeCreateDto dto);
    Task<EmployeeResponseDto?> UpdateEmployeeAsync(int id, EmployeeUpdateDto dto);
    Task<bool> DeleteEmployeeAsync(int id);
}
