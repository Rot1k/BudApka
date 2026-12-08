#if DEBUG || USABILITY_TEST
namespace BudApka;

public partial class MainPage
{
    private async Task ShowUsabilityScenariosAsync()
    {
        const string newRequest = "1. Нова заявка";
        const string compareOffers = "2. Заявка з відповідями";
        const string recordVisit = "3. Майстра обрано";

        string? choice = await DisplayActionSheetAsync(
            "Почати сценарій заново? Поточний тестовий стан буде замінено.",
            "Закрити", null, newRequest, compareOffers, recordVisit);
        var scenario = choice switch
        {
            newRequest => UsabilityScenario.NewRequest,
            compareOffers => UsabilityScenario.CompareOffers,
            recordVisit => UsabilityScenario.RecordVisit,
            _ => (UsabilityScenario?)null,
        };
        if (scenario is not { } selectedScenario)
        {
            return;
        }

        _lastRenderedScreen = null;
        _clientOrdersFilter.Reset();
        _clientOrdersFilter.IsExpanded = false;
        _viewModel.PrepareUsabilityScenario(selectedScenario);
        if (selectedScenario != UsabilityScenario.NewRequest)
        {
            NavigateTab("Orders");
        }
    }
}
#endif
