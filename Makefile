.PHONY: build test release clean

SRC   = src/Brezel/Brezel.csproj
TESTS = tests/Brezel.Tests/
UI    = src/Brezel/Web/ui
# cross compiling AOT to another arch is a pain (see publish.sh), so build for this machine
ARCH  = $(if $(filter aarch64 arm64,$(shell uname -m)),arm64,x64)
RID  ?= linux-$(ARCH)

build: $(UI)/node_modules
	dotnet build $(SRC) -c Release

test: $(UI)/node_modules
	dotnet test $(TESTS)
	cd $(UI) && npm test

release: $(UI)/node_modules
	dotnet publish $(SRC) -c Release -r $(RID) --self-contained true -o dist/$(RID)
	cp dist/$(RID)/brezel dist/brezel-$(RID)

# the ui is embedded by the dotnet build, it only needs the packages
$(UI)/node_modules: $(UI)/package-lock.json
	cd $(UI) && npm ci
	touch $@

clean:
	rm -rf dist/
	dotnet clean $(SRC)
