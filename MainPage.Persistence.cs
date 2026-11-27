namespace BudApka;

public partial class MainPage
{
    static readonly TimeSpan _saveDelay = TimeSpan.FromMilliseconds(500);
    readonly LocalStateStore _stateStore = new(FileSystem.AppDataDirectory);
    long _stateSequence;
    bool _isSaveScheduled;
    bool _allowStateSave = true;
    Window? _lifecycleWindow;

#if DEBUG
    async Task ResetDebugStateAsync()
    {
        bool confirmed = await DisplayAlertAsync(
            "Скинути всі дані застосунку?",
            "Локальні заявки, чернетки, профілі, відгуки та додані фото буде видалено.",
            "Скинути",
            "Скасувати");
        if (!confirmed || Window is not { } window || !_allowStateSave)
        {
            return;
        }

        if (!_stateStore.Reset(++_stateSequence))
        {
            await DisplayAlertAsync("Дані не скинуто", "Спробуйте ще раз.", "Готово");
            return;
        }

        _allowStateSave = false;
        StopTrackingWindow();
        Preferences.Default.Remove(App.ThemePreferenceKey);
        if (Application.Current is { } app)
        {
            app.RequestedThemeChanged -= OnRequestedThemeChanged;
            app.UserAppTheme = AppTheme.Light;
        }

        window.Page = new AppShell();
    }
#endif

    void RestoreState()
    {
        var snapshot = _stateStore.Load();
        if (snapshot == null)
        {
            return;
        }

        _viewModel.RestoreSnapshot(snapshot);
        _stateStore.DeleteUnusedPhotos(snapshot.PhotoPaths());
    }

    // Collapses bursts of UI updates into one write.
    void ScheduleStateSave()
    {
        if (!_allowStateSave || _isSaveScheduled)
        {
            return;
        }

        _isSaveScheduled = true;
        Dispatcher.DispatchDelayed(_saveDelay, () =>
        {
            _isSaveScheduled = false;
            if (!_allowStateSave)
            {
                return;
            }

            var snapshot = _viewModel.CreateSnapshot();
            long sequence = ++_stateSequence;
            _ = Task.Run(() => _stateStore.Save(snapshot, sequence));
        });
    }

    void SaveStateNow() => _stateStore.Save(_viewModel.CreateSnapshot(), ++_stateSequence);

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (Window == null || Window == _lifecycleWindow)
        {
            return;
        }

        StopTrackingWindow();
        _lifecycleWindow = Window;
        // Text fields update the view model without re-rendering, so save on leaving too.
        _lifecycleWindow.Stopped += OnWindowStopped;
        _lifecycleWindow.Destroying += OnWindowStopped;
    }

    void StopTrackingWindow()
    {
        if (_lifecycleWindow is { } window)
        {
            window.Stopped -= OnWindowStopped;
            window.Destroying -= OnWindowStopped;
            _lifecycleWindow = null;
        }
    }

    void OnWindowStopped(object? sender, EventArgs args)
    {
        if (_allowStateSave)
        {
            SaveStateNow();
        }
    }
}
