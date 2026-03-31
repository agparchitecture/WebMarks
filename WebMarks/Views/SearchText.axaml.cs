using System;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;

using ReactiveUI.Avalonia;

namespace WebMarks.Views;

public partial class SearchText : UserControl
{

    public static readonly StyledProperty<bool> ShowTitleProperty =
        AvaloniaProperty.Register<SearchText, bool>(nameof(ShowTitle), true);

    public static readonly StyledProperty<string> TitleTextProperty =
        AvaloniaProperty.Register<SearchText, string>(nameof(TitleText), "Titre");

    public static readonly StyledProperty<string> WatermarkProperty =
        AvaloniaProperty.Register<SearchText, string>(nameof(Watermark), "Watermark");

    public static readonly StyledProperty<bool> ShowButtonProperty =
        AvaloniaProperty.Register<SearchText, bool>(nameof(ShowButton), true);

    public static readonly StyledProperty<string> SearchedTextProperty =
        AvaloniaProperty.Register<SearchText, string>(nameof(SearchedText), "");

    public static readonly StyledProperty<int> DelayProperty =
        AvaloniaProperty.Register<SearchText, int>(nameof(Delay), 500);


    private readonly CompositeDisposable disposables = [];

    public bool ShowTitle
    {
        get => GetValue(ShowTitleProperty);
        set => SetValue(ShowTitleProperty, value);
    }

    public bool ShowButton
    {
        get => GetValue(ShowButtonProperty);
        set => SetValue(ShowButtonProperty, value);
    }

    public string SearchedText
    {
        get => GetValue(SearchedTextProperty);
        set => SetValue(SearchedTextProperty, value);
    }

    public string Watermark
    {
        get => GetValue(WatermarkProperty);
        set => SetValue(WatermarkProperty, value);
    }

    public string TitleText
    {
        get => GetValue(TitleTextProperty);
        set => SetValue(TitleTextProperty, value);
    }

    public int Delay
    {
        get => GetValue(DelayProperty);
        set => SetValue(DelayProperty, value);
    }


    public SearchText()
    {
        InitializeComponent();

        // 1. DU TEXTBOX VERS LA PROPRIÉTÉ (Votre code existant avec Throttle)
        /*InternalSearchBox.GetObservable(TextBox.TextProperty)
            .Throttle(TimeSpan.FromMilliseconds(Delay))
            .ObserveOn(AvaloniaScheduler.Instance)
            .Subscribe(text =>
            {
                // On ne met à jour que si c'est différent pour éviter les boucles infinies
                if (SearchedText != text)
                    SearchedText = text ?? "";
            })
            .DisposeWith(disposables);

        // 2. DE LA PROPRIÉTÉ VERS LE TEXTBOX (Ce qui manque)
        // Quand le ViewModel change SearchedText, on doit l'écrire dans la TextBox
        this.GetObservable(SearchedTextProperty)
            .ObserveOn(AvaloniaScheduler.Instance)
            .Subscribe(text =>
            {
                if (InternalSearchBox.Text != text)
                    InternalSearchBox.Text = text ?? "";
            })
            .DisposeWith(disposables);*/

        // On écoute les changements de la TextBox interne
        InternalSearchBox.GetObservable(TextBox.TextProperty)
            .Throttle(TimeSpan.FromMilliseconds(Delay)) // Attend X ms de silence
            .ObserveOn(AvaloniaScheduler.Instance)      // Revient sur le thread UI
            .Subscribe(text =>
            {
                SearchedText = text ?? ""; // Met à jour la propriété publique
            })
            .DisposeWith(disposables);

        // Efface la TextBox
        /*ClearButton.Click += (s, e) =>
        {
            if (string.IsNullOrWhiteSpace(InternalSearchBox.Text))
                return;

            InternalSearchBox.Text = "";
        };*/

        // Précisez les types génériques : <HandlerType, EventArgsType>
        Observable.FromEventPattern<EventHandler<RoutedEventArgs>, RoutedEventArgs>(
            h => ClearButton.Click += h,
            h => ClearButton.Click -= h)
            .Subscribe(_ =>
            {
                if (!string.IsNullOrWhiteSpace(InternalSearchBox.Text))
                    InternalSearchBox.Text = "";
            })
            .DisposeWith(disposables);
    }

}
