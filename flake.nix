{
  description = "Pomonon Arena Champions Server";

  inputs = {
    nixpkgs.url = "github:nixos/nixpkgs/nixos-unstable";
    flake-utils.url = "github:numtide/flake-utils";
  };

  outputs = {
    nixpkgs,
    flake-utils,
    ...
  }:
    flake-utils.lib.eachDefaultSystem (system: let
      pkgs = nixpkgs.legacyPackages.${system};

      dotnet = pkgs.dotnetCorePackages.combinePackages [
        pkgs.dotnet-sdk_10
        pkgs.dotnet-sdk_8
      ];
    in {
      devShells.default = pkgs.mkShell {
        DOTNET_ROOT = dotnet;

        packages = [
          dotnet
        ];
      };
    });
}
