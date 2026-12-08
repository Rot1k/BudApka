#if DEBUG || USABILITY_TEST
namespace BudApka;

internal enum UsabilityScenario
{
    NewRequest,
    CompareOffers,
    RecordVisit,
}

internal sealed partial class PrototypeViewModel
{
    internal void PrepareUsabilityScenario(UsabilityScenario scenario)
    {
        RestoreSnapshot(new PrototypeViewModel().CreateSnapshot());
        CurrentOrder = null;
        ViewedRequest = null;
        Code = "";
        _mode = AccountMode.Client;
        _screen = "Home";

        if (scenario != UsabilityScenario.NewRequest)
        {
            var order = CreateUsabilityOrder(_nextRequestId++, scenario);
            _orders.Add(order.Request.Id, order);
        }

        NotifyAll();
    }

    private static RepairOrder CreateUsabilityOrder(int id, UsabilityScenario scenario)
    {
        var area = new WorkArea("UA80000000000093317", "UA80000000000093317-city",
            "UA80000000000126643", "Київ · Голосіївський");
        var category = RepairCatalog.Find("plumbing")!;
        var request = new RepairRequest(id, category.Id, category.Name, "Підтікає під мийкою",
            "Під кухонною мийкою збирається вода.", "", "", area, null);
        var order = new RepairOrder(request, "вул. Тестова, 10")
        {
            Status = OrderStatus.HasResponses,
        };
        order.Offers.Add(CreateDemoOffer(category.Name));
        order.Offers.Add(new MasterOffer("lab4-iryna", "Ірина Савчук", category.Name, 6,
            "Можу приїхати завтра ввечері.", "1 400 грн", "master_iryna.jpg"));
        order.Offers.Add(new MasterOffer("lab4-maksym", "Максим Бойко", category.Name, 4,
            "Огляну місце протікання та запропоную ремонт.", "1 000 грн", ""));

        if (scenario == UsabilityScenario.RecordVisit)
        {
            order.SelectedMaster = order.Offers[0];
            order.Status = OrderStatus.MasterSelected;
            order.Messages.Add(new ChatMessage("Вітаю! Можу прийти завтра після 17:00.",
                "10:24", false));
        }

        return order;
    }

    private static MasterOffer CreateDemoOffer(string category) =>
        new(DemoMasterId, "Олександр Коваль", category, 8,
            "Можу взятися за роботу й уточнити деталі.", "1 200 грн", "master_oleksandr.jpg");
}
#endif
