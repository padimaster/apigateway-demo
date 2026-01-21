namespace ApiEmployee.Models.DTOs;

public class EmployeeCreateDto
{
    public string DocumentId { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
}
