.PHONY: up down reset build logs ps clean dev-employee dev-gateway dev

# Container commands
up: ## Start all services with podman-compose
	cd infrastructure && podman-compose up -d --build

down: ## Stop all services
	cd infrastructure && podman-compose down

reset: ## Stop services, remove volumes, and restart fresh
	cd infrastructure && podman-compose down -v && podman-compose up -d --build

build: ## Build containers without starting
	cd infrastructure && podman-compose build

logs: ## Show logs from all services
	cd infrastructure && podman-compose logs -f

ps: ## Show running containers
	cd infrastructure && podman-compose ps

clean: ## Stop services and remove all volumes and images
	cd infrastructure && podman-compose down -v --rmi local

# Local development commands
db: ## Start only PostgreSQL database for local development
	cd infrastructure && podman-compose up -d postgres

db-stop: ## Stop PostgreSQL database
	cd infrastructure && podman-compose stop postgres

db-logs: ## Show PostgreSQL logs
	cd infrastructure && podman-compose logs -f postgres

dev-employee: ## Run ApiEmployee locally (port 5001)
	cd src/ApiEmployee && dotnet run --urls "http://localhost:5001"

dev-gateway: ## Run ApiGateway locally (port 5000)
	cd src/ApiGateway && dotnet run --urls "http://localhost:5000"

dev: ## Start DB + show instructions for running services locally
	@cd infrastructure && podman-compose up -d postgres
	@echo "PostgreSQL started on port 5432"
	@echo "Run 'make dev-employee' in one terminal and 'make dev-gateway' in another"

# Build commands
build-dotnet: ## Build .NET solution
	dotnet build Microservices.sln

restore: ## Restore NuGet packages
	dotnet restore Microservices.sln

# Database commands
migrate: ## Create a new EF Core migration (usage: make migrate NAME=MigrationName)
	cd src/ApiEmployee && dotnet ef migrations add $(NAME)

db-update: ## Apply pending migrations
	cd src/ApiEmployee && dotnet ef database update

# Help
help: ## Show this help message
	@grep -E '^[a-zA-Z_-]+:.*?## .*$$' $(MAKEFILE_LIST) | sort | awk 'BEGIN {FS = ":.*?## "}; {printf "\033[36m%-15s\033[0m %s\n", $$1, $$2}'

.DEFAULT_GOAL := help
