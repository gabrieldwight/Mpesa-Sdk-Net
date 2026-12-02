using MpesaMaui.ViewModels;

namespace MpesaMaui.Views;

public partial class C2BPaymentPage : ContentPage
{
	public C2BPaymentPage(C2BPaymentViewModel viewModel)
	{
		BindingContext = viewModel;
		InitializeComponent();
	}
}
