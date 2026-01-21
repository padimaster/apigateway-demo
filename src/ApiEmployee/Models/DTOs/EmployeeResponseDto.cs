namespace ApiEmployee.Models.DTOs;

public class EmployeeResponseDto
{
    public int Id { get; set; }
    public string DocumentId { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName => $"{FirstName} {LastName}";
}
