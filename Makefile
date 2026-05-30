.PHONY: build test release clean

SRC   = src/Brezel/Brezel.csproj
TESTS = tests/Brezel.Tests/
RID  ?= linux-x64

build:
	dotnet build $(SRC) -c Release

test:
	dotnet test $(TESTS)

release:
	dotnet publish $(SRC) -c Release -r $(RID) --self-contained true -o dist/$(RID)

clean:
	rm -rf dist/
	dotnet clean $(SRC)
