using Microsoft.Maui.Controls.Shapes;

namespace BudApka;

public partial class MainPage
{
    View MasterProfile()
    {
        if (_viewModel.CurrentOrder is not { } order)
        {
            return Orders();
        }

        var master = order.PreviewedMaster ?? order.Offers.LastOrDefault();
        if (master == null)
        {
            return Responses();
        }

        var r = Root(
            "Познайомтеся з майстром",
            "Профіль, досвід і відгуки перед вибором. Усі дані демонстраційні."
        );
        var card = new VerticalStackLayout { Spacing = 8 };
        card.Add(Body(master.Name, 20));
        card.Add(Body(master.Specialty, 14));
        card.Add(MasterStatsView(master.Id));
        if (master.Id == PrototypeViewModel.LocalMasterId)
        {
            if (!string.IsNullOrWhiteSpace(_viewModel.MasterAbout))
            {
                card.Add(Body(_viewModel.MasterAbout));
            }
            if (_viewModel.MasterPortfolioPhotoPath.Length > 0)
            {
                card.Add(new Image
                {
                    Source = ImageSource.FromFile(_viewModel.MasterPortfolioPhotoPath),
                    HeightRequest = 180,
                    Aspect = Aspect.AspectFit,
                });
            }
        }
        else
        {
            if (master.PhotoAsset.Length > 0)
            {
                card.Add(new Image
                {
                    Source = master.PhotoAsset,
                    HeightRequest = 90,
                    Aspect = Aspect.AspectFit,
                });
            }
            card.Add(Body("Демонстраційний профіль", 14, true));
            card.Add(Body($"Досвід · {master.Years} років", 14));
        }
        card.Add(Body(master.Message));
        if (master.Price.Length > 0)
        {
            card.Add(Body(master.Price + " · довідкова ціна"));
        }
        r.Add(Card(card));
        r.Add(MasterReviewsView(master.Id));
        r.Add(
            CreateAsyncButton("Обрати майстра", true, () =>
                ConfirmMasterAsync(order, master)
            )
        );
        r.Add(Body("Після вибору майстер отримає точну адресу, а ви — доступ до чату.", 14, true));
        r.Add(CreateButton("До відповідей майстрів", false, () =>
            _viewModel.CurrentScreen = "Responses"));
        return r;
    }

    async Task ConfirmMasterAsync(RepairOrder order, MasterOffer master)
    {
        bool confirmed = await DisplayAlertAsync(
            $"Обрати майстра: {master.Name}?",
            "Точна адреса стане доступною цьому майстру після підтвердження.",
            "Обрати майстра",
            "Повернутися");
        if (confirmed)
        {
            _viewModel.ChooseMaster(order, master);
        }
    }

    View Chats()
    {
        var page = Root("Чати");
        bool client = _viewModel.Mode == AccountMode.Client;
        var conversations = _viewModel.Orders.Where(_viewModel.CanChat).ToArray();
        foreach (var order in conversations)
        {
            var card = new VerticalStackLayout { Spacing = 8 };
            card.Add(Body($"№{order.Request.Id} · {order.Request.Category}", 16, true));
            if (client && order.SelectedMaster is { } master)
            {
                card.Add(Body(master.Name));
            }

            card.Add(CreateButton("Відкрити чат", false, () =>
                _viewModel.OpenOrder(order, "Chat"), "chat"));
            page.Add(Card(card));
        }

        if (conversations.Length == 0)
        {
            page.Add(Card(Body("Активних розмов поки немає.")));
            page.Add(CreateButton(client ? "До замовлень" : "До заявок", true, () =>
                _viewModel.CurrentScreen = client ? "Orders" : "AvailableRequests"));
        }

        return page;
    }

    View Chat()
    {
        if (_viewModel.CurrentOrder is not { } order || !_viewModel.CanChat(order))
        {
            return Chats();
        }

        var mode = _viewModel.Mode;
        var r = Root(
            _viewModel.Mode == AccountMode.Master
                ? "Клієнт"
                : order.SelectedMaster?.Name ?? "Олександр Коваль",
            _viewModel.Mode == AccountMode.Master
                ? $"Клієнт обрав вас · заявка №{order.Request.Id}."
                : $"Майстра обрано · заявка №{order.Request.Id}."
        );
        r.Add(
            Card(
                new VerticalStackLayout
                {
                    Spacing = 8,
                    Children =
                    {
                        Body(
                            _viewModel.Mode == AccountMode.Master
                                ? "КЛІЄНТ ОБРАВ ВАС"
                                : "ОБРАНИЙ МАЙСТЕР",
                            12,
                            true
                        ),
                        new Label
                        {
                            Text = order.Request.Category,
                            FontFamily = "Manrope",
                            FontSize = 18,
                            FontAttributes = FontAttributes.Bold,
                            TextColor = ThemeColor("#202823", "#F4F7FB"),
                        },
                        Body(order.SelectedMaster is { Price.Length: > 0 } master
                            ? $"Орієнтир майстра: {master.Price}{Environment.NewLine}"
                                + "Точна адреса: " + order.ExactAddress
                            : "Точна адреса: " + order.ExactAddress, 14),
                    },
                }
            )
        );
        r.Add(Card(VisitSection(order)));
        r.Add(Body("Демо-чат · повідомлення зберігаються в цій сесії.", 14, true));
        var messages = new VerticalStackLayout { Spacing = 12 };
        foreach (var message in order.Messages)
        {
            messages.Add(ChatBubble(message));
        }
        r.Add(messages);

        r.Add(Body("Повідомлення", 14));
        var entry = Field("Напишіть повідомлення", value => order.SetMessageDraft(mode, value));
        entry.Text = order.GetMessageDraft(mode);
        SemanticProperties.SetDescription(entry, "Текст повідомлення");
        var send = ButtonStyle("Додати повідомлення", false);
        send.ImageSource = Icon("send");
        send.IsEnabled = !string.IsNullOrWhiteSpace(entry.Text);
        var feedback = Body("", 14, true);
        feedback.IsVisible = false;
        entry.TextChanged += (_, e) =>
            send.IsEnabled = !string.IsNullOrWhiteSpace(e.NewTextValue);
        BindButtonAction(send, () =>
        {
            if (_viewModel.Mode == mode && _viewModel.AddChatMessage(order))
            {
                messages.Add(ChatBubble(order.Messages[^1]));
                entry.Text = "";
                feedback.Text = _viewModel.CanRecordVisit(order)
                    && order.RecordedVisitText.Length == 0
                    ? "Повідомлення додано. Після домовленості збережіть час візиту."
                    : "Додано до демо-чату.";
                feedback.IsVisible = true;
                SemanticScreenReader.Default.Announce(feedback.Text);
            }
        });
        r.Add(entry);
        r.Add(send);
        r.Add(feedback);

        return r;
    }

    View VisitSection(RepairOrder order)
    {
        var section = new VerticalStackLayout { Spacing = 8 };
        bool canRecord = _viewModel.CanRecordVisit(order);
        bool hasRecordedVisit = order.RecordedVisitText.Length > 0;
        section.Add(Body(hasRecordedVisit
            ? "Час візиту: " + order.RecordedVisitText
            : canRecord ? "Час візиту ще не збережено." : "Час візиту ще не погоджено.", 14));

        if (order.VisitProposal is { } proposal)
        {
            section.Add(VisitProposalCard(order, proposal));
        }

        if (canRecord)
        {
            string title = hasRecordedVisit ? "Змінити час візиту" : "Зберегти час візиту";
            section.Add(CreateButton(title, true, () =>
                _viewModel.CurrentScreen = "VisitDetails", "calendar"));
        }
        else if (_viewModel.CanProposeVisit(order))
        {
            string title = order.Status == OrderStatus.VisitRecorded
                ? "Перенести візит" : "Запропонувати час візиту";
            section.Add(CreateButton(title, true, () =>
                _viewModel.CurrentScreen = "VisitDetails", "calendar"));
        }

        return section;
    }

    View VisitProposalCard(RepairOrder order, VisitProposal proposal)
    {
        bool mine = proposal.ProposedBy == _viewModel.Mode;
        string author = mine ? "Ви"
            : proposal.ProposedBy == AccountMode.Client ? "Клієнт" : "Майстер";
        var content = new VerticalStackLayout { Spacing = 8 };
        content.Add(Body("ПРОПОЗИЦІЯ НОВОГО ЧАСУ", 12, true));
        content.Add(WithIcon("calendar", Body(proposal.Text)));
        content.Add(Body($"Запропонував(-ла): {author}", 14, true));
        content.Add(Body(proposal.Status switch
        {
            VisitProposalStatus.Pending when mine => "Очікує відповіді співрозмовника.",
            VisitProposalStatus.Pending => "Очікує вашої відповіді.",
            VisitProposalStatus.Accepted => "Підтверджено. Час візиту оновлено.",
            VisitProposalStatus.Declined => "Відхилено. Чинний час не змінився.",
            VisitProposalStatus.ClosedForCompletion =>
                "Пропозицію закрито. Майстер повідомив про виконання роботи.",
            _ => "Пропозицію скасовано.",
        }, 14));

        if (proposal.Status != VisitProposalStatus.Pending)
        {
            return Card(content);
        }

        if (mine)
        {
            content.Add(CreateButton("Скасувати пропозицію", false, () =>
                _viewModel.WithdrawVisitProposal(order)));
        }
        else
        {
            content.Add(CreateButton("Підтвердити час", true, () =>
                _viewModel.RespondToVisitProposal(order, true), "check"));
            content.Add(CreateButton("Відхилити", false, () =>
                _viewModel.RespondToVisitProposal(order, false), "close"));
        }

        return Card(content);
    }

    View ChatBubble(ChatMessage message)
    {
        bool mine = message.FromClient == (_viewModel.Mode == AccountMode.Client);
        var bubble = new VerticalStackLayout
        {
            Spacing = 6,
            Children =
            {
                Body(message.Text),
                Body((mine ? "Ви" : "Співрозмовник") + " · " + message.Time, 14, true),
            },
        };
        return new Border
        {
            BackgroundColor = ThemeColor(
                mine ? "#FFF5D6" : "#FFFFFF", mine ? "#3B3423" : "#202833"),
            Stroke = ThemeColor("#E3E7DF", "#344151"),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            Padding = 12,
            Margin = mine ? new Thickness(24, 0, 0, 0) : new Thickness(0, 0, 24, 0),
            Content = bubble,
            HorizontalOptions = mine ? LayoutOptions.End : LayoutOptions.Start,
        };
    }
}
