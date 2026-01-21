using ApiEmployee.Models;
using ApiEmployee.Models.DTOs;
using ApiEmployee.Repositories;
using AutoMapper;

namespace ApiEmployee.Services;

public class EmployeeService : IEmployeeService
{
    private readonly IEmployeeRepository _repository;
    private readonly IMapper _mapper;

    public EmployeeService(IEmployeeRepository repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<IEnumerable<EmployeeResponseDto>> GetAllEmployeesAsync()
    {
        var employees = await _repository.GetAllAsync();
        return _mapper.Map<IEnumerable<EmployeeResponseDto>>(employees);
    }

    public async Task<EmployeeResponseDto?> GetEmployeeByIdAsync(int id)
    {
        var employee = await _repository.GetByIdAsync(id);
        return employee == null ? null : _mapper.Map<EmployeeResponseDto>(employee);
    }

    public async Task<EmployeeResponseDto> CreateEmployeeAsync(EmployeeCreateDto dto)
    {
        var employee = _mapper.Map<Employee>(dto);
        var created = await _repository.CreateAsync(employee);
        return _mapper.Map<EmployeeResponseDto>(created);
    }

    public async Task<EmployeeResponseDto?> UpdateEmployeeAsync(int id, EmployeeUpdateDto dto)
    {
        var employee = _mapper.Map<Employee>(dto);
        var updated = await _repository.UpdateAsync(id, employee);
        return updated == null ? null : _mapper.Map<EmployeeResponseDto>(updated);
    }

    public async Task<bool> DeleteEmployeeAsync(int id)
    {
        return await _repository.DeleteAsync(id);
    }
}
