// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Net;
using System.Text;
using Cake.Common.Build.GitLabCI;
using Cake.Common.Build.GitLabCI.Commands.NuGet;
using Cake.Common.Tests.Fixtures.Build;
using Cake.Core;
using Cake.Testing;
using NSubstitute;

namespace Cake.Common.Tests.Unit.Build.GitLabCI;

public sealed class GitLabCICommandsTests
{
    public sealed class TheConstructor
    {
        [Fact]
        public void Should_Throw_If_FileSystem_Is_Null()
        {
            // When
            var result = Record.Exception(() => new GitLabCICommands(null));

            // Then
            AssertEx.IsArgumentNullException(result, "fileSystem");
        }

        [Fact]
        public void Should_Throw_If_FileSystem_Is_Null_With_Environment()
        {
            // Given
            var fixture = new GitLabNuGetLoginCommandsFixture();

            // When
            var result = Record.Exception(() => new GitLabCICommands(null, fixture.Environment, _ => new HttpClient()));

            // Then
            AssertEx.IsArgumentNullException(result, "fileSystem");
        }

        [Fact]
        public void Should_Throw_If_Environment_Is_Null()
        {
            // Given
            var fixture = new GitLabNuGetLoginCommandsFixture();

            // When
            var result = Record.Exception(() => new GitLabCICommands(fixture.FileSystem, null, _ => new HttpClient()));

            // Then
            AssertEx.IsArgumentNullException(result, "environment");
        }

        [Fact]
        public void Should_Throw_If_CreateHttpClient_Is_Null()
        {
            // Given
            var fixture = new GitLabNuGetLoginCommandsFixture();

            // When
            var result = Record.Exception(() => new GitLabCICommands(fixture.FileSystem, fixture.Environment, null));

            // Then
            AssertEx.IsArgumentNullException(result, "createHttpClient");
        }
    }

    public sealed class TheSetEnvironmentVariableMethod
    {
        [Fact]
        public void Should_Throw_If_EnvPath_Is_Null()
        {
            // Given
            var commands = new GitLabCIFixture().CreateGitLabCIService().Commands;

            // When
            var result = Record.Exception(() => commands.SetEnvironmentVariable(null, null, null));

            // Then
            AssertEx.IsArgumentNullException(result, "envPath");
        }

        [Fact]
        public void Should_Throw_If_Key_Is_Null()
        {
            // Given
            var commands = new GitLabCIFixture().CreateGitLabCIService().Commands;
            var envPath = "cake.env";

            // When
            var result = Record.Exception(() => commands.SetEnvironmentVariable(envPath, null, null));

            // Then
            AssertEx.IsArgumentNullException(result, "key");
        }

        [Fact]
        public void Should_Throw_If_Value_Is_Null()
        {
            // Given
            var commands = new GitLabCIFixture().CreateGitLabCIService().Commands;
            var envPath = "cake.env";
            var key = "Key";

            // When
            var result = Record.Exception(() => commands.SetEnvironmentVariable(envPath, key, null));

            // Then
            AssertEx.IsArgumentNullException(result, "value");
        }

        [Fact]
        public void Should_SetEnvironmentVariable()
        {
            // Given
            var gitLabCIFixture = new GitLabCIFixture();
            var commands = gitLabCIFixture.CreateGitLabCIService().Commands;
            var envPath = "cake.env";
            var key = "Key";
            var value = "Value";

            // When
            commands.SetEnvironmentVariable(envPath, key, value);

            // Then
            Assert.Equal(
                @"Key=Value
".NormalizeLineEndings(),
                gitLabCIFixture.FileSystem.GetFile("cake.env").GetTextContent().NormalizeLineEndings());
        }
    }

    public sealed class TheNuGetLoginMethod
    {
        [Fact]
        public async Task Should_Return_Api_Key_When_Login_With_UserName_Only()
        {
            // Given
            var fixture = new GitLabNuGetLoginCommandsFixture();
            var commands = fixture.CreateGitLabCICommands();

            // When
            var apiKey = await commands.NuGetLogin("testuser", TestContext.Current.CancellationToken);

            // Then
            Assert.Equal("expected-api-key-default-url", apiKey);
        }

        [Fact]
        public async Task Should_Send_UserName_And_Token_Type()
        {
            // Given
            var fixture = new GitLabNuGetLoginCommandsFixture();
            var commands = fixture.CreateGitLabCICommands();

            // When
            await commands.NuGetLogin("testuser", TestContext.Current.CancellationToken);

            // Then
            Assert.Equal("""{"username":"testuser","tokenType":"ApiKey"}""", fixture.LastRequestBody);
        }

        [Fact]
        public async Task Should_Return_Api_Key_When_Settings_Use_Custom_Token_Service_Url()
        {
            // Given
            var fixture = new GitLabNuGetLoginCommandsFixture();
            var commands = fixture.CreateGitLabCICommands();
            var settings = new GitLabNuGetLoginSettings(
                "testuser",
                TokenServiceUrl: GitLabNuGetLoginCommandsFixture.TokenServiceUrl);

            // When
            var apiKey = await commands.NuGetLogin(settings, TestContext.Current.CancellationToken);

            // Then
            Assert.Equal("expected-api-key", apiKey);
        }

        [Fact]
        public async Task Should_Return_Api_Key_When_Settings_Use_Custom_Id_Token_Variable()
        {
            // Given
            var fixture = new GitLabNuGetLoginCommandsFixture();
            fixture.Environment.GetEnvironmentVariable(GitLabNuGetLoginCommandsFixture.DefaultIdTokenVariable).Returns((string)null);
            fixture.Environment.GetEnvironmentVariable(GitLabNuGetLoginCommandsFixture.CustomIdTokenVariable).Returns(GitLabNuGetLoginCommandsFixture.OidcJwt);
            var commands = fixture.CreateGitLabCICommands();
            var settings = new GitLabNuGetLoginSettings("testuser", GitLabNuGetLoginCommandsFixture.CustomIdTokenVariable);

            // When
            var apiKey = await commands.NuGetLogin(settings, TestContext.Current.CancellationToken);

            // Then
            Assert.Equal("expected-api-key-default-url", apiKey);
        }

        [Fact]
        public async Task Should_Throw_If_Settings_Is_Null()
        {
            // Given
            var commands = new GitLabNuGetLoginCommandsFixture().CreateGitLabCICommands();

            // When
            var result = await Record.ExceptionAsync(() => commands.NuGetLogin((GitLabNuGetLoginSettings)null, TestContext.Current.CancellationToken));

            // Then
            AssertEx.IsArgumentNullException(result, "settings");
        }

        [Fact]
        public async Task Should_Throw_If_UserName_Is_Null()
        {
            // Given
            var commands = new GitLabNuGetLoginCommandsFixture().CreateGitLabCICommands();

            // When
            var result = await Record.ExceptionAsync(() => commands.NuGetLogin((string)null, TestContext.Current.CancellationToken));

            // Then
            AssertEx.IsArgumentNullException(result, "userName");
        }

        [Fact]
        public async Task Should_Throw_If_UserName_Is_Whitespace()
        {
            // Given
            var commands = new GitLabNuGetLoginCommandsFixture().CreateGitLabCICommands();

            // When
            var result = await Record.ExceptionAsync(() => commands.NuGetLogin("  ", TestContext.Current.CancellationToken));

            // Then
            Assert.IsType<ArgumentException>(result);
            Assert.Equal("userName", ((ArgumentException)result).ParamName);
        }

        [Fact]
        public async Task Should_Throw_If_Settings_UserName_Is_Whitespace()
        {
            // Given
            var commands = new GitLabNuGetLoginCommandsFixture().CreateGitLabCICommands();
            var settings = new GitLabNuGetLoginSettings("  ");

            // When
            var result = await Record.ExceptionAsync(() => commands.NuGetLogin(settings, TestContext.Current.CancellationToken));

            // Then
            Assert.IsType<ArgumentException>(result);
            Assert.Equal("userName", ((ArgumentException)result).ParamName);
        }

        [Fact]
        public async Task Should_Throw_If_Id_Token_Variable_Is_Null()
        {
            // Given
            var commands = new GitLabNuGetLoginCommandsFixture().CreateGitLabCICommands();
            var settings = new GitLabNuGetLoginSettings("user", IdTokenVariable: null);

            // When
            var result = await Record.ExceptionAsync(() => commands.NuGetLogin(settings, TestContext.Current.CancellationToken));

            // Then
            AssertEx.IsArgumentNullException(result, "idTokenVariable");
        }

        [Fact]
        public async Task Should_Throw_If_Id_Token_Variable_Is_Whitespace()
        {
            // Given
            var commands = new GitLabNuGetLoginCommandsFixture().CreateGitLabCICommands();
            var settings = new GitLabNuGetLoginSettings("user", IdTokenVariable: "  ");

            // When
            var result = await Record.ExceptionAsync(() => commands.NuGetLogin(settings, TestContext.Current.CancellationToken));

            // Then
            Assert.IsType<ArgumentException>(result);
            Assert.Equal("idTokenVariable", ((ArgumentException)result).ParamName);
        }

        [Fact]
        public async Task Should_Throw_If_Token_Service_Url_Is_Null()
        {
            // Given
            var commands = new GitLabNuGetLoginCommandsFixture().CreateGitLabCICommands();
            var settings = new GitLabNuGetLoginSettings("user", TokenServiceUrl: null);

            // When
            var result = await Record.ExceptionAsync(() => commands.NuGetLogin(settings, TestContext.Current.CancellationToken));

            // Then
            AssertEx.IsArgumentNullException(result, "tokenServiceUrl");
        }

        [Fact]
        public async Task Should_Throw_If_Token_Service_Url_Is_Whitespace()
        {
            // Given
            var commands = new GitLabNuGetLoginCommandsFixture().CreateGitLabCICommands();
            var settings = new GitLabNuGetLoginSettings("user", TokenServiceUrl: "  ");

            // When
            var result = await Record.ExceptionAsync(() => commands.NuGetLogin(settings, TestContext.Current.CancellationToken));

            // Then
            Assert.IsType<ArgumentException>(result);
            Assert.Equal("tokenServiceUrl", ((ArgumentException)result).ParamName);
        }

        [Fact]
        public async Task Should_Throw_If_Missing_Id_Token()
        {
            // Given
            var fixture = new GitLabNuGetLoginCommandsFixture();
            fixture.Environment.GetEnvironmentVariable(GitLabNuGetLoginCommandsFixture.DefaultIdTokenVariable).Returns((string)null);
            var commands = fixture.CreateGitLabCICommands();

            // When
            var result = await Record.ExceptionAsync(() => commands.NuGetLogin("user", TestContext.Current.CancellationToken));

            // Then
            AssertEx.IsCakeException(
                result,
                "Missing GitLab CI/CD ID token environment variable \"NUGET_ID_TOKEN\". Declare it in .gitlab-ci.yml using id_tokens: NUGET_ID_TOKEN: aud: \"https://www.nuget.org\".");
        }

        [Fact]
        public async Task Should_Throw_If_Token_Exchange_Fails_With_Json_Error()
        {
            // Given
            var fixture = new FailingTokenExchangeGitLabNuGetLoginFixture();
            var commands = fixture.CreateGitLabCICommands();
            var settings = new GitLabNuGetLoginSettings("user", TokenServiceUrl: GitLabNuGetLoginCommandsFixture.TokenServiceUrl);

            // When
            var result = await Record.ExceptionAsync(() => commands.NuGetLogin(settings, TestContext.Current.CancellationToken));

            // Then
            AssertEx.IsCakeException(result, "Token exchange failed (422 UnprocessableEntity): invalid_grant");
        }

        [Fact]
        public async Task Should_Throw_If_Token_Exchange_Fails_With_Plain_Text_Error()
        {
            // Given
            var fixture = new PlainTextErrorGitLabNuGetLoginFixture();
            var commands = fixture.CreateGitLabCICommands();

            // When
            var result = await Record.ExceptionAsync(() => commands.NuGetLogin("user", TestContext.Current.CancellationToken));

            // Then
            AssertEx.IsCakeException(result, "Token exchange failed (401 Unauthorized): no policy matched");
        }

        [Fact]
        public async Task Should_Throw_If_Response_Does_Not_Contain_Api_Key()
        {
            // Given
            var fixture = new MissingApiKeyGitLabNuGetLoginFixture();
            var commands = fixture.CreateGitLabCICommands();

            // When
            var result = await Record.ExceptionAsync(() => commands.NuGetLogin("user", TestContext.Current.CancellationToken));

            // Then
            AssertEx.IsCakeException(result, "Response did not contain \"apiKey\".");
        }

        [Fact]
        public async Task Should_Throw_If_Commands_Created_Without_Environment()
        {
            // Given
            var fixture = new GitLabNuGetLoginCommandsFixture();
            var commands = new GitLabCICommands(fixture.FileSystem);

            // When
            var result = await Record.ExceptionAsync(() => commands.NuGetLogin("user", TestContext.Current.CancellationToken));

            // Then
            Assert.IsType<InvalidOperationException>(result);
        }

        [Fact]
        public async Task Should_Be_Supported_Via_Provider()
        {
            // Given
            var fixture = new GitLabCIFixture();
            fixture.IsRunningOnGitLabCI();
            fixture.Environment.GetEnvironmentVariable("NUGET_ID_TOKEN").Returns((string)null);
            var commands = fixture.CreateGitLabCIService().Commands;

            // When
            var result = await Record.ExceptionAsync(() => commands.NuGetLogin("user", TestContext.Current.CancellationToken));

            // Then (provider-created commands get past the "not supported" guard to the ID token check)
            Assert.IsType<CakeException>(result);
        }

        private sealed class FailingTokenExchangeGitLabNuGetLoginFixture : GitLabNuGetLoginCommandsFixture
        {
            protected override Task<HttpResponseMessage> HandleAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                if (request.Method == HttpMethod.Post && request.RequestUri?.AbsoluteUri == TokenServiceUrl)
                {
                    return Task.FromResult(new HttpResponseMessage(HttpStatusCode.UnprocessableEntity)
                    {
                        Content = new StringContent(
                            """
                            {
                                "error": "invalid_grant"
                            }
                            """,
                            Encoding.UTF8,
                            "application/json")
                    });
                }

                return base.HandleAsync(request, cancellationToken);
            }
        }

        private sealed class PlainTextErrorGitLabNuGetLoginFixture : GitLabNuGetLoginCommandsFixture
        {
            protected override Task<HttpResponseMessage> HandleAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized)
                {
                    Content = new StringContent("no policy matched", Encoding.UTF8, "text/plain")
                });
            }
        }

        private sealed class MissingApiKeyGitLabNuGetLoginFixture : GitLabNuGetLoginCommandsFixture
        {
            protected override Task<HttpResponseMessage> HandleAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(
                        """
                        {
                        }
                        """,
                        Encoding.UTF8,
                        "application/json")
                });
            }
        }
    }
}
