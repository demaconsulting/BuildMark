## SbomMark

### Verification Approach

SbomMark is an OTS tool that embeds a CycloneDX 1.6 and an SPDX 2.3 SBOM in the tool package during
`dotnet pack`. Its `sbommark` command verifies that the SBOMs describe the files of the package and
checks them against a conformance profile. SbomMark is verified by three complementary layers of
evidence.

First, the CI build job runs the tool's built-in self-validation (`--validate`), which exercises SBOM
generation and package verification and writes the results to a TRX file consumed by ReqStream.

Second, after `dotnet pack` the CI build job loops over the packages in
`src/DemaConsulting.BuildMark/bin/Release/*.nupkg` and, for each package it just built, runs
`dotnet sbommark verify <package>` and `dotnet sbommark check <package> --profile ntia-2021`. Either
command exits with an error on any finding, so a package whose SBOMs do not match its files, or that
lacks an NTIA 2021 minimum element, fails the build. An informational step also runs
`dotnet sbommark check <package> --profile bsi-tr-03183-2` for each package; it reports the BSI
TR-03183-2 status and never fails the job.

Third, the CI build job runs FileAssert, which asserts that the package contains exactly one CycloneDX
1.6 and one SPDX 2.3 SBOM at their standard paths.

### Evidence

The CI pipeline steps execute:

```bash
dotnet sbommark --validate --results artifacts/sbommark-self-validation-{os}.trx
dotnet sbommark verify <package>
dotnet sbommark check <package> --profile ntia-2021
dotnet fileassert --results artifacts/fileassert-sbommark-{os}.trx sbommark
```

The resulting TRX files are consumed by ReqStream to satisfy the OTS requirement.

### Test Scenarios

- *SbomMarkTool_GenerateBothFormats*: SbomMark self-validation generates the SBOMs of a package;
  expects both a CycloneDX and an SPDX document.
- *SbomMarkTool_VerifyPackage*: SbomMark self-validation verifies a package against its embedded
  SBOMs; expects that the package matches its SBOMs.
- *SbomMark_PackageSboms*: after `dotnet pack`, FileAssert checks the entries of the tool package;
  expects one `_manifest/cyclonedx_1.6/manifest.cdx.json` entry that names CycloneDX and one
  `_manifest/spdx_2.3/manifest.spdx.json` entry that names SPDX-2.3.
