# Microservices Backlog

## Project Overview

Microservices architecture using the API Gateway pattern in .NET.

---

## 1. ApiGateway

Entry point that controls and manages all client requests.

### Tasks

- [ ] Create .NET Web API project `ApiGateway`
- [ ] Configure Ocelot as API Gateway
- [ ] Define routing rules to forward requests to `ApiEmployee`
- [ ] Add basic request validation
- [ ] Configure CORS policies

---

## 2. ApiEmployee

Contains business logic related to employees.

### Database Schema

**Table: Employee**

| Field     | Type         | Description          |
|-----------|--------------|----------------------|
| Id        | int          | Primary key          |
| DocumentId| string       | Cedula               |
| FirstName | string       | Employee first name  |
| LastName  | string       | Employee last name   |

### Tasks

- [ ] Create .NET Web API project `ApiEmployee`
- [ ] Create `Employee` model
- [ ] Configure Entity Framework Core with SQL Server/SQLite
- [ ] Create `EmployeeController` with CRUD endpoints:
  - `GET /api/employees` - Get all employees
  - `GET /api/employees/{id}` - Get employee by id
  - `POST /api/employees` - Create employee
  - `PUT /api/employees/{id}` - Update employee
  - `DELETE /api/employees/{id}` - Delete employee
- [ ] Create `EmployeeService` for business logic
- [ ] Create `EmployeeRepository` for data access

---

## Architecture

```
Client -> ApiGateway (Ocelot) -> ApiEmployee
```

All requests must pass through `ApiGateway`, which validates, redirects, and controls access to `ApiEmployee`.
