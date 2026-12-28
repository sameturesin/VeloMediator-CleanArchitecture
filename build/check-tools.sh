#!/usr/bin/env bash
# Tries the two packages that are not part of an application: the migration tool and the templates.
#   build/check-tools.sh            checks that migration/after is what the tool makes of migration/before
#   build/check-tools.sh --update   writes migration/after again
set -euo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)
version=$(sed -n 's#.*<VeloMediatorVersion>\(.*\)</VeloMediatorVersion>.*#\1#p' "$root/Directory.Packages.props")
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT

echo "== Migration tool $version"
dotnet tool install VeloMediator.Migration --version "$version" --tool-path "$work/tools"
cp "$root"/migration/Directory.* "$work"
mkdir "$work/shop" && cp "$root"/migration/before/*.cs* "$work/shop"
cd "$work/shop"
dotnet run >"$work/before.txt"
rm -r bin obj
# The tool only writes when Git can take its changes back.
git init -q && git add . && git -c user.name=check -c user.email=check@example.invalid commit -qm before
"$work/tools/velomediator-migrate" --write --commands-and-queries
dotnet run >"$work/after.txt"
diff "$work/before.txt" "$work/after.txt"
echo "The program prints the same before and after."
rm -r bin obj
if [ "${1:-}" = --update ]; then
  mkdir -p "$root/migration/after" && cp ./*.cs* "$root/migration/after"
else
  diff -r --exclude bin --exclude obj --exclude .git . "$root/migration/after"
fi

echo "== Templates $version"
export DOTNET_CLI_HOME="$work/home"
# People write "dotnet new install VeloMediator.Templates@$version". The file does the same without a search on nuget.org.
curl -fsSL -o "$work/templates.nupkg" "https://api.nuget.org/v3-flatcontainer/velomediator.templates/$version/velomediator.templates.$version.nupkg"
dotnet new install "$work/templates.nupkg"
mkdir "$work/new" && cd "$work/new"
echo '<Project />' | tee Directory.Build.props >Directory.Packages.props
cat >New.csproj <<X
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net10.0</TargetFramework><Nullable>enable</Nullable><ImplicitUsings>enable</ImplicitUsings></PropertyGroup>
  <ItemGroup><PackageReference Include="VeloMediator" Version="$version" /></ItemGroup>
</Project>
X
dotnet new velo-module -n ReviewsModule
dotnet new velo-command -n WriteReview --response Guid
dotnet new velo-query -n GetReview --response 'string?'
dotnet new velo-notification -n ReviewWritten --strategy Background
dotnet build
