// *****************************************************************************
// TestClientBaseAddress.cs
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
using GitHubAuth.Jwt;

namespace GitHubAuth.Testing;

[TestClass]
public class TestClientBaseAddress
{
    private static readonly IGitHubJwt Jwt = new GitHubJwtWithRS256("sample_key.pem", 123456);

    /// <summary>
    /// A handler that records the URI of every request before passing it to the <see cref="FakeGitHubMessageHandler"/>
    /// </summary>
    private sealed class RecordingHandler : DelegatingHandler
    {
        public List<Uri?> RequestUris { get; } = new();

        public RecordingHandler() : base(new FakeGitHubMessageHandler())
        {
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestUris.Add(request.RequestUri);
            return base.SendAsync(request, cancellationToken);
        }
    }

    [TestMethod]
    public void TestGetTokenUsesApiUrlWhenClientHasNoBaseAddress()
    {
        // A plain HttpClient, as in "GetClient = () => new HttpClient()", has no BaseAddress
        var handler = new RecordingHandler();
        var authenticator = new AppAuthenticator(Jwt) { GetClient = () => new HttpClient(handler, false) };

        var authData = authenticator.GetToken(40000000L);

        Assert.AreEqual("ghs_v5xXNXICdEtmQgW4nIX3RwptMsV0r402BEql", authData.Token);
        CollectionAssert.AreEqual(new Uri?[]
        {
            new Uri("https://api.github.com/app/installations"),
            new Uri("https://api.github.com/app/installations/40000000/access_tokens")
        }, handler.RequestUris);
    }

    [TestMethod]
    public void TestGetTokenKeepsClientBaseAddress()
    {
        var handler = new RecordingHandler();
        var authenticator = new AppAuthenticator(Jwt) { GetClient = () => new HttpClient(handler, false) { BaseAddress = new Uri("http://localhost") } };

        var authData = authenticator.GetToken(40000000L);

        Assert.AreEqual("ghs_v5xXNXICdEtmQgW4nIX3RwptMsV0r402BEql", authData.Token);
        CollectionAssert.AreEqual(new Uri?[]
        {
            new Uri("http://localhost/app/installations"),
            new Uri("http://localhost/app/installations/40000000/access_tokens")
        }, handler.RequestUris);
    }
}
