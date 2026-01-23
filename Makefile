.PHONY: build clean test coverage prepare-test coverage-html bdd bdd-up bdd-down bdd-run pack

build:
	dotnet build RedisCache.sln

clean:
	dotnet clean RedisCache.sln

test:
	dotnet test RedisCache.sln

bdd:
	dotnet test RedisCache.BddTests/RedisCache.BddTests.csproj

bdd-up:
	docker compose up -d

bdd-down:
	docker compose down

bdd-run:
	docker compose up -d
	dotnet test RedisCache.BddTests/RedisCache.BddTests.csproj
	docker compose down

coverage:
	dotnet test RedisCache.sln --collect:"XPlat Code Coverage" --settings coverlet.runsettings

prepare-test:
	@if [ ! -f .config/dotnet-tools.json ]; then dotnet new tool-manifest; fi
	@dotnet tool install dotnet-reportgenerator-globaltool || true
	@dotnet tool restore

coverage-html: coverage
	dotnet tool restore
	dotnet reportgenerator -reports:"./RedisCache.Tests/TestResults/**/coverage.cobertura.xml" -targetdir:"./coveragereport" -reporttypes:Html
	@echo "Coverage report generated at coveragereport/index.html"

pack:
	dotnet pack RedisCache/RedisCache.csproj -c Release -o ./nupkg
