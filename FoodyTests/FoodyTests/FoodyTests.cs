using System.Net;
using System.Text.Json;
using FoodyTests.DTOs;
using RestSharp;
using RestSharp.Authenticators;

namespace FoodyTests
{
    [TestFixture]
    public class FoodyTests
    {
        private const string BaseUrl = "http://softuni-qa-loadbalancer-2137572849.eu-north-1.elb.amazonaws.com:86";
        private const string UserName = "YOUR_USERNAME";
        private const string Password = "YOUR_PASSWORD";

        private RestClient client;
        private static string lastCreatedFoodId;

        [OneTimeSetUp]
        public void Setup()
        {
            string token = GetJwtToken(UserName, Password);

            var options = new RestClientOptions(BaseUrl)
            {
                Authenticator = new JwtAuthenticator(token)
            };

            client = new RestClient(options);
        }

        [OneTimeTearDown]
        public void TearDown()
        {
            client?.Dispose();
        }

        private static string GetJwtToken(string userName, string password)
        {
            using var authClient = new RestClient(BaseUrl);

            var request = new RestRequest("/api/User/Authentication", Method.Post);
            request.AddJsonBody(new { userName, password });

            var response = authClient.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK),
                $"Authentication failed: {response.Content}");

            var content = JsonSerializer.Deserialize<JsonElement>(response.Content!);
            string? token = content.GetProperty("accessToken").GetString();

            Assert.That(token, Is.Not.Null.And.Not.Empty, "The access token is null or empty.");

            return token!;
        }

        [Test, Order(1)]
        public void CreateFood_WithRequiredFields_ShouldReturnCreated()
        {
            var food = new FoodDTO
            {
                Name = "Test Food " + DateTime.Now.Ticks,
                Description = "Test food description",
                Url = ""
            };

            var request = new RestRequest("/api/Food/Create", Method.Post);
            request.AddJsonBody(food);

            var response = client.Execute(request);
            var body = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!);

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
                Assert.That(body?.FoodId, Is.Not.Null.And.Not.Empty);
            });

            lastCreatedFoodId = body!.FoodId!;
        }

        [Test, Order(2)]
        public void EditFoodTitle_ShouldReturnOk()
        {
            var request = new RestRequest("/api/Food/Edit/{foodId}", Method.Patch);
            request.AddUrlSegment("foodId", lastCreatedFoodId);
            request.AddJsonBody(new[]
            {
                new { path = "/name", op = "replace", value = "Edited Food Title" }
            });

            var response = client.Execute(request);
            var body = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!);

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body?.Msg, Is.EqualTo("Successfully edited"));
            });
        }

        [Test, Order(3)]
        public void GetAllFoods_ShouldReturnNonEmptyArray()
        {
            var request = new RestRequest("/api/Food/All", Method.Get);

            var response = client.Execute(request);
            var foods = JsonSerializer.Deserialize<List<JsonElement>>(response.Content!);

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(foods, Is.Not.Null.And.Not.Empty);
            });
        }

        [Test, Order(4)]
        public void DeleteFood_ShouldReturnOk()
        {
            var request = new RestRequest("/api/Food/Delete/{foodId}", Method.Delete);
            request.AddUrlSegment("foodId", lastCreatedFoodId);

            var response = client.Execute(request);
            var body = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!);

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body?.Msg, Is.EqualTo("Deleted successfully!"));
            });
        }

        [Test, Order(5)]
        public void CreateFood_WithoutRequiredFields_ShouldReturnBadRequest()
        {
            var food = new FoodDTO
            {
                Name = "",
                Description = ""
            };

            var request = new RestRequest("/api/Food/Create", Method.Post);
            request.AddJsonBody(food);

            var response = client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test, Order(6)]
        public void EditNonExistingFood_ShouldReturnNotFound()
        {
            string fakeId = "000000000000000000000000";

            var request = new RestRequest("/api/Food/Edit/{foodId}", Method.Patch);
            request.AddUrlSegment("foodId", fakeId);
            request.AddJsonBody(new[]
            {
                new { path = "/name", op = "replace", value = "Non-existing Food" }
            });

            var response = client.Execute(request);
            var body = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!);

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
                Assert.That(body?.Msg, Does.Contain("No food revues..."));
            });
        }

        [Test, Order(7)]
        public void DeleteNonExistingFood_ShouldReturnBadRequest()
        {
            string fakeId = "000000000000000000000000";

            var request = new RestRequest("/api/Food/Delete/{foodId}", Method.Delete);
            request.AddUrlSegment("foodId", fakeId);

            var response = client.Execute(request);
            var body = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!);

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                Assert.That(body?.Msg, Is.EqualTo("Unable to delete this food revue!"));
            });
        }
    }
}
