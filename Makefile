.PHONY: build clean test coverage prepare-test coverage-html

build:
	dotnet build RedisCache.sln

clean:
	dotnet clean RedisCache.sln

test:
	dotnet test RedisCache.sln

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
