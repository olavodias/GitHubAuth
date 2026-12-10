// *****************************************************************************
// TestClientHeaders.cs
//
// Author:
//       Han Ming <han.miing555@gmail.com>
//
// Copyright (c) 2023 Olavo Henrique Dias
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in
// all copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
// THE SOFTWARE.
// *****************************************************************************
using System;
using System.Net.Http.Headers;
using GitHubAuth.Jwt;

namespace GitHubAuth.Testing;

[TestClass]
public class TestClientHeaders
{
    private static readonly IGitHubJwt Jwt = new GitHubJwtWithRS256("sample_key.pem", 123456);

    /// <summary>
    /// A handler that records the headers of every request before passing it to the <see cref="FakeGitHubMessageHandler"/>
    /// </summary>
    private sealed class RecordingHandler : DelegatingHandler
    {
        public List<HttpRequestHeaders> RequestHeaders { get; } = new();

        public RecordingHandler() : base(new FakeGitHubMessageHandler())
        {
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestHeaders.Add(request.Headers);
            return base.SendAsync(request, cancellationToken);
        }
    }

    [TestMethod]
    public void TestGetTokenKeepsHeadersOfSharedClient()
    {
        // A single HttpClient shared by the application and the authenticator
        var sharedClient = new HttpClient(new FakeGitHubMessageHandler()) { BaseAddress = new Uri("http://localhost") };
        sharedClient.DefaultRequestHeaders.Add("User-Agent", "MyService/1.0");
        sharedClient.DefaultRequestHeaders.Add("X-Custom-Header", "keep-me");

        var authenticator = new AppAuthenticator(Jwt) { GetClient = () => sharedClient };
        authenticator.GetToken(40000000L);

        Assert.AreEqual("MyService/1.0", sharedClient.DefaultRequestHeaders.UserAgent.ToString());
        Assert.IsTrue(sharedClient.DefaultRequestHeaders.Contains("X-Custom-Header"));
        Assert.IsNull(sharedClient.DefaultRequestHeaders.Authorization);
    }

    [TestMethod]
    public void TestGetTokenSendsGitHubHeaders()
    {
        var handler = new RecordingHandler();
        var authenticator = new AppAuthenticator(Jwt) { GetClient = () => new HttpClient(handler, false) { BaseAddress = new Uri("http://localhost") } };

        authenticator.GetToken(40000000L);

        Assert.AreEqual(2, handler.RequestHeaders.Count);
        foreach (var headers in handler.RequestHeaders)
        {
            Assert.AreEqual("Bearer", headers.Authorization?.Scheme);
            Assert.AreEqual(Jwt.Token, headers.Authorization?.Parameter);
            Assert.AreEqual("application/vnd.github+json", headers.Accept.ToString());
            Assert.AreEqual(nameof(AppAuthenticator), headers.UserAgent.ToString());
        }
    }
}
