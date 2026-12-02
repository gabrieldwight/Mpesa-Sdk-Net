using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Controls.UserDialogs.Maui;
using MpesaMaui.Models;
using MpesaMaui.Navigation;
using MpesaMaui.Views;
using MpesaSdk;
using MpesaSdk.Dtos;
using MpesaSdk.Exceptions;
using MpesaSdk.Interfaces;

namespace MpesaMaui.ViewModels;

public partial class C2BPaymentViewModel : ViewModelBase
{
	private readonly IMpesaClient _mpesaClient;
	private readonly IUserDialogs _dialogs;
	private readonly MpesaAPIConfiguration _configuration = new();

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(SimulateC2BCommand))]
	private string _amount = string.Empty;

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(SimulateC2BCommand))]
	private string _paymentReference = string.Empty;

	public C2BPaymentViewModel(INavigationService navigationService, IMpesaClient mpesaClient, IUserDialogs dialogs)
		: base(navigationService)
	{
		Title = "M-Pesa C2B Simulation";
		_mpesaClient = mpesaClient;
		_dialogs = dialogs;
	}

	private bool CanSimulateC2B() => !string.IsNullOrWhiteSpace(Amount) && !string.IsNullOrWhiteSpace(PaymentReference);

	[RelayCommand(CanExecute = nameof(CanSimulateC2B))]
	private async Task SimulateC2BAsync()
	{
		try
		{
			var request = new CustomerToBusinessSimulate(
				_configuration.C2BShortCode,
				Transaction_Type.CustomerPayBillOnline,
				Amount,
				_configuration.C2BMSISDNTest,
				PaymentReference);

			var response = await _mpesaClient.MakeC2BPaymentAsync(request, await RetrieveAccessToken());
			_dialogs.Alert(new AlertConfig()
				.SetTitle("C2B simulation submitted")
				.SetMessage($"Response code: {response.ResponseCode}"));
		}
		catch (MpesaAPIException ex)
		{
			_dialogs.Alert(new AlertConfig().SetTitle("M-Pesa error").SetMessage(ex.Message));
		}
		catch (Exception ex)
		{
			_dialogs.Alert(new AlertConfig().SetTitle("Error").SetMessage(ex.Message));
		}
	}

	[RelayCommand]
	private Task ReturnToStkAsync() => NavigationService.NavigateToAsync("//MpesaPushStkPage");

	private Task<string> RetrieveAccessToken() =>
		_mpesaClient.GetAuthTokenAsync(_configuration.ConsumerKey, _configuration.ConsumerSecret);
}
