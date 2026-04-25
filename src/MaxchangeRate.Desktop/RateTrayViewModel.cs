using System.ComponentModel;
using System.Diagnostics;
using MaxchangeRate.Core;

namespace MaxchangeRate.Desktop;

internal sealed class RateTrayViewModel : INotifyPropertyChanged, IDisposable
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromHours(4);
    private static readonly Uri SourcePage = new("https://www.sampath.lk/rates-and-charges?activeTab=exchange-rates");

    private readonly SampathRateService service;
    private readonly CancellationTokenSource disposeCts = new();

    private BankRate? currentRate;
    private DateTimeOffset? lastRefresh;
    private string? errorMessage;
    private bool isLoading;

    public RateTrayViewModel(SampathRateService? service = null)
    {
        this.service = service ?? new SampathRateService();
        RefreshCommand = new AsyncCommand(RefreshAsync);
        OpenSourceCommand = new RelayCommand(OpenSourcePage);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public AsyncCommand RefreshCommand { get; }

    public RelayCommand OpenSourceCommand { get; }

    public string RateHeader
    {
        get
        {
            if (currentRate is not null)
            {
                return $"Sampath GBP T/T Buying: {currentRate.ExactDisplay}";
            }

            return isLoading ? "Sampath GBP T/T Buying: loading..." : "Sampath GBP T/T Buying: unavailable";
        }
    }

    public string LastSyncedHeader
    {
        get
        {
            if (lastRefresh is null)
            {
                return "Last synced: never";
            }

            return $"Last synced: {lastRefresh.Value.LocalDateTime:g}";
        }
    }

    public string TooltipText
    {
        get
        {
            if (currentRate is not null)
            {
                return $"GBP T/T Buying {currentRate.MenuDisplay}";
            }

            return isLoading ? "Loading latest GBP rate..." : "GBP rate unavailable";
        }
    }

    public string MenuBarTitle
    {
        get
        {
            if (currentRate is not null)
            {
                return $"£ {currentRate.MenuDisplay}";
            }

            return isLoading ? "£ ..." : "£ --";
        }
    }

    public string ErrorHeader => errorMessage is null ? "No errors" : errorMessage;

    public bool HasError => errorMessage is not null;

    public async Task StartAsync()
    {
        await RefreshAsync().ConfigureAwait(false);
        _ = RunRefreshLoopAsync(disposeCts.Token);
    }

    public async Task RefreshAsync()
    {
        IsLoading = true;

        try
        {
            CurrentRate = await service.FetchGbpBuyingRateAsync(disposeCts.Token).ConfigureAwait(false);
            LastRefresh = DateTimeOffset.Now;
            ErrorMessage = null;
        }
        catch (OperationCanceledException) when (disposeCts.IsCancellationRequested)
        {
        }
        catch (Exception error)
        {
            ErrorMessage = error.Message;
        }
        finally
        {
            IsLoading = false;
        }
    }

    public void Dispose()
    {
        disposeCts.Cancel();
        disposeCts.Dispose();
    }

    private async Task RunRefreshLoopAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var timer = new PeriodicTimer(RefreshInterval);

            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
            {
                await RefreshAsync().ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    private void OpenSourcePage()
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = SourcePage.ToString(),
            UseShellExecute = true
        });
    }

    private BankRate? CurrentRate
    {
        set
        {
            currentRate = value;
            RaiseDisplayChanged();
        }
    }

    private DateTimeOffset? LastRefresh
    {
        set
        {
            lastRefresh = value;
            OnPropertyChanged(nameof(LastSyncedHeader));
        }
    }

    private string? ErrorMessage
    {
        set
        {
            errorMessage = value;
            OnPropertyChanged(nameof(ErrorHeader));
            OnPropertyChanged(nameof(HasError));
        }
    }

    private bool IsLoading
    {
        set
        {
            isLoading = value;
            RefreshCommand.RaiseCanExecuteChanged();
            RaiseDisplayChanged();
        }
    }

    private void RaiseDisplayChanged()
    {
        OnPropertyChanged(nameof(RateHeader));
        OnPropertyChanged(nameof(MenuBarTitle));
        OnPropertyChanged(nameof(TooltipText));
    }

    private void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
