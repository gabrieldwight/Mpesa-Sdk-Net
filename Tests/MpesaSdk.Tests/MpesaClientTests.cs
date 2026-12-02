using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using MpesaSdk.Dtos;
using MpesaSdk.Exceptions;
using Xunit;

namespace MpesaSdk.Tests;

public sealed class MpesaClientTests
{
	[Fact]
	public async Task GetAuthTokenAsync_SendsBasicCredentialsAndReturnsToken()
	{
		var handler = new RecordingHandler(_ => JsonResponse("{\"access_token\":\"token-123\",\"expires_in\":\"3599\"}"));
		using var client = CreateClient(handler);
		var sut = new MpesaClient(client);

		var token = await sut.GetAuthTokenAsync("consumer-key", "consumer-secret");

		Assert.Equal("token-123", token);
		Assert.Equal(HttpMethod.Get, handler.Request!.Method);
		Assert.Equal("oauth/v1/generate?grant_type=client_credentials", handler.Request.RequestUri!.PathAndQuery.TrimStart('/'));
		Assert.Equal("Basic Y29uc3VtZXIta2V5OmNvbnN1bWVyLXNlY3JldA==", handler.Request.Headers.Authorization!.ToString());
	}

	[Fact]
	public async Task MakeC2BPaymentAsync_PostsSandboxSimulationPayloadAndBearerToken()
	{
		var handler = new RecordingHandler(_ => JsonResponse("{\"ResponseCode\":\"0\",\"ResponseDescription\":\"Accepted\"}"));
		using var client = CreateClient(handler);
		var sut = new MpesaClient(client);
		var request = new CustomerToBusinessSimulate("600000", "CustomerPayBillOnline", "100", "254712345678", "INV-100");

		var response = await sut.MakeC2BPaymentAsync(request, "sandbox-token");

		Assert.Equal("0", response.ResponseCode);
		Assert.Equal("Bearer sandbox-token", handler.Request!.Headers.Authorization!.ToString());
		Assert.Equal("mpesa/c2b/v1/simulate", handler.Request.RequestUri!.PathAndQuery.TrimStart('/'));
		using var payload = JsonDocument.Parse(handler.RequestBody!);
		Assert.Equal("600000", payload.RootElement.GetProperty("ShortCode").GetString());
		Assert.Equal("100", payload.RootElement.GetProperty("Amount").GetString());
		Assert.Equal("INV-100", payload.RootElement.GetProperty("BillRefNumber").GetString());
	}

	[Fact]
	public async Task MakeLipaNaMpesaOnlinePaymentAsync_DeserializesStkResponse()
	{
		var handler = new RecordingHandler(_ => JsonResponse("{\"MerchantRequestID\":\"merchant-1\",\"CheckoutRequestID\":\"checkout-1\",\"ResponseCode\":\"0\",\"CustomerMessage\":\"Success\"}"));
		using var client = CreateClient(handler);
		var sut = new MpesaClient(client);
		var request = new LipaNaMpesaOnline(
			"600000", new DateTime(2026, 12, 2, 4, 50, 40), Transaction_Type.CustomerPayBillOnline,
			"100", "254712345678", "600000", "254712345678", "https://example.test/callback",
			"INV100", "Test payment", "passkey");

		var response = await sut.MakeLipaNaMpesaOnlinePaymentAsync(request, "stk-token");

		Assert.Equal("merchant-1", response.MerchantRequestID);
		Assert.Equal("checkout-1", response.CheckoutRequestID);
		Assert.Equal("mpesa/stkpush/v1/processrequest", handler.Request!.RequestUri!.PathAndQuery.TrimStart('/'));
		Assert.Equal("stk-token", handler.Request.Headers.Authorization!.Parameter);
	}

	[Fact]
	public async Task MakeC2BPaymentAsync_InvalidRequestThrowsBeforeNetworkCall()
	{
		var handler = new RecordingHandler(_ => JsonResponse("{}"));
		using var client = CreateClient(handler);
		var sut = new MpesaClient(client);
		var request = new CustomerToBusinessSimulate("", "CustomerPayBillOnline", "100", "254712345678", "INV-100");

		var exception = await Assert.ThrowsAsync<MpesaAPIException>(() => sut.MakeC2BPaymentAsync(request, "token"));

		Assert.Equal(HttpStatusCode.BadRequest, exception.StatusCode);
		Assert.Null(handler.Request);
	}

	private static HttpClient CreateClient(RecordingHandler handler)
	{
		return new HttpClient(handler) { BaseAddress = new Uri("https://sandbox.safaricom.co.ke/") };
	}

	private static HttpResponseMessage JsonResponse(string json)
	{
		return new HttpResponseMessage(HttpStatusCode.OK)
		{
			Content = new StringContent(json, Encoding.UTF8, "application/json")
		};
	}

	private sealed class RecordingHandler : HttpMessageHandler
	{
		private readonly Func<HttpRequestMessage, HttpResponseMessage> _responseFactory;
		public HttpRequestMessage? Request { get; private set; }
		public string? RequestBody { get; private set; }

		public RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory)
		{
			_responseFactory = responseFactory;
		}

		protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
		{
			Request = request;
			RequestBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
			return _responseFactory(request);
		}
	}
}
