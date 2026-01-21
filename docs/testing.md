# Create employee
curl -X POST http://localhost:5050/api/employees \
  -H "Content-Type: application/json" \
  -d '{"documentId":"1234567890","firstName":"Alex","lastName":"Padilla"}'

curl -X POST http://localhost:5050/api/employees \
-H "Content-Type: application/json" \
-d '{"documentId":"3456789012","firstName":"Ariel","lastName":"Sanchez"}'

# Get all employees
curl http://localhost:5050/api/employees

# Get by ID
curl http://localhost:5050/api/employees/1

curl -X PUT http://localhost:5050/api/employees/1 \
  -H "Content-Type: application/json" \
  -d '{"documentId":"12345678","firstName":"Juan Carlos","lastName":"Perez"}'

# Delete
curl -X DELETE http://localhost:5050/api/employees/1



# DIRECT
# Get all employees
curl http://localhost:5001/api/employees