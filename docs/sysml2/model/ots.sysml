package OtsDependencies {
    private import SoftwareItemMetadata::*;

    doc /* Off-the-shelf (OTS) runtime dependencies linked into and shipped with BuildMark. */

    part def YamlDotNet {
        doc /* OTS: YAML parsing library used to read/write .buildmark.yaml configuration. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/yaml-dot-net.md");
            verificationFiles = ("docs/verification/ots/yaml-dot-net.md");
            requirementFiles = ("docs/reqstream/ots/yaml-dot-net.yaml");
        }
    }

    part def GraphQLClient {
        doc /* OTS: GraphQL client library used to query the GitHub GraphQL API. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/graphql-client.md");
            verificationFiles = ("docs/verification/ots/graphql-client.md");
            requirementFiles = ("docs/reqstream/ots/graphql-client.yaml");
            testFiles = ("test/DemaConsulting.BuildMark.Tests/OtsSoftwareTests/GraphQLClientTests.cs");
        }
    }

    part def HelpCards {
        doc /* OTS: DemaConsulting.HelpCards library that serves the built-in help command. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/help-cards.md");
            verificationFiles = ("docs/verification/ots/help-cards.md");
            requirementFiles = ("docs/reqstream/ots/help-cards.yaml");
        }
    }

    part def TestResults {
        doc /* OTS: DemaConsulting.TestResults library used to write self-validation results as TRX or JUnit XML. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/test-results.md");
            verificationFiles = ("docs/verification/ots/test-results.md");
            requirementFiles = ("docs/reqstream/ots/test-results.yaml");
        }
    }
}
