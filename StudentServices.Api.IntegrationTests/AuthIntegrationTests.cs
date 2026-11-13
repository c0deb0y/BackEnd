using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using StudentServices.Api.Models;

namespace StudentServices.Api.IntegrationTests;

[TestClass]
public sealed class AuthIntegrationTests : IntegrationTestBase
{
    [TestMethod]
    public async Task Login_ReturnsSignedTokenWithSingleRole()
    {
        var login = await SignInAsync(Roles.User);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(login.AccessToken);
        Assert.AreEqual(Roles.User, jwt.Claims.Single(claim => claim.Type == "role").Value);
        Assert.IsTrue(login.ExpiresAt > DateTime.UtcNow);
        Assert.IsTrue(jwt.Claims.Any(claim => claim.Type == "sub"));
        await using var db = Database.CreateContext();
        var user = db.Users.Single(user => user.Username == login.Username);
        Assert.AreNotEqual("IntegrationTest!2026", user.PasswordHash);
    }

    [TestMethod]
    public async Task Login_RejectsUnknownUserAndWrongPasswordWithSameError()
    {
        using var unknown = await Client.PostAsJsonAsync("/api/v1/auth/login", new { username = "missing", password = "wrong" });
        using var wrong = await Client.PostAsJsonAsync("/api/v1/auth/login", new { username = $"{Database.DataPrefix}-admin", password = "wrong" });
        Assert.AreEqual(HttpStatusCode.Unauthorized, unknown.StatusCode);
        Assert.AreEqual(HttpStatusCode.Unauthorized, wrong.StatusCode);
        var unknownBody = await unknown.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>();
        var wrongBody = await wrong.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>();
        Assert.AreEqual(unknownBody!.Title, wrongBody!.Title);
        Assert.AreEqual("no-store", wrong.Headers.CacheControl!.ToString());
    }

    [TestMethod]
    public async Task Login_RejectsEmptyCredentials()
    {
        using var response = await Client.PostAsJsonAsync("/api/v1/auth/login", new { username = "", password = "" });
        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task Controllers_RequireAdminRole()
    {
        foreach (var path in new[] { "/api/v1/students", "/api/v1/courses" })
        {
            Client.DefaultRequestHeaders.Authorization = null;
            Assert.AreEqual(HttpStatusCode.Unauthorized, (await Client.GetAsync(path)).StatusCode);
        }
        await SignInAsync(Roles.User);
        foreach (var path in new[] { "/api/v1/students", "/api/v1/courses" })
            Assert.AreEqual(HttpStatusCode.Forbidden, (await Client.GetAsync(path)).StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden,
            (await Client.PostAsJsonAsync("/api/v1/students", CreateRequest())).StatusCode);
    }

    [TestMethod]
    public async Task Controllers_RejectTamperedToken()
    {
        var login = await SignInAsync(Roles.User);
        var parts = login.AccessToken.Split('.');
        var payload = Encoding.UTF8.GetString(Base64UrlEncoder.DecodeBytes(parts[1]));
        parts[1] = Base64UrlEncoder.Encode(payload.Replace("\"role\":\"user\"", "\"role\":\"admin\""));
        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", string.Join('.', parts));
        Assert.AreEqual(HttpStatusCode.Unauthorized, (await Client.GetAsync("/api/v1/courses")).StatusCode);
    }

    [TestMethod]
    [DataRow("expired")]
    [DataRow("issuer")]
    [DataRow("audience")]
    [DataRow("signature")]
    public async Task Controllers_RejectInvalidJwt(string failure)
    {
        var settings = JwtSettings;
        var now = DateTime.UtcNow;
        var token = new JwtSecurityToken(
            issuer: failure == "issuer" ? "wrong-issuer" : settings.Issuer,
            audience: failure == "audience" ? "wrong-audience" : settings.Audience,
            claims: [new System.Security.Claims.Claim("role", Roles.Admin)],
            notBefore: now.AddMinutes(-10),
            expires: failure == "expired" ? now.AddMinutes(-1) : now.AddMinutes(5),
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
                failure == "signature" ? new string('x', 64) : settings.SigningKey)), SecurityAlgorithms.HmacSha256));
        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
        Assert.AreEqual(HttpStatusCode.Unauthorized, (await Client.GetAsync("/api/v1/courses")).StatusCode);
    }
}
