using System;
using System.Reactive.Linq;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using ReactiveUI;
using ReactiveUI.Avalonia;
using static System.Net.Mime.MediaTypeNames;


namespace WebMarks.Views;

public partial class ProgressCancelable : UserControl
{
    public static readonly StyledProperty<string> TextProperty =
    AvaloniaProperty.Register<ProgressCancelable, string>(nameof(Text), "");

    public static readonly StyledProperty<int> MinValueProperty =
    AvaloniaProperty.Register<ProgressCancelable, int>(nameof(MinValue), 0);

    public static readonly StyledProperty<int> MaxValueProperty =
    AvaloniaProperty.Register<ProgressCancelable, int>(nameof(MaxValue), 100);

    public static readonly StyledProperty<int> ValueProperty =
    AvaloniaProperty.Register<ProgressCancelable, int>(nameof(Value), 0);

    public static readonly StyledProperty<ICommand?> PauseCommandProperty =
    AvaloniaProperty.Register<ProgressCancelable, ICommand?>(nameof(PauseCommand), null);
    public static readonly StyledProperty<ICommand?> ResumeCommandProperty =
    AvaloniaProperty.Register<ProgressCancelable, ICommand?>(nameof(ResumeCommand), null);

    public static readonly StyledProperty<ICommand?> CancelCommandProperty =
    AvaloniaProperty.Register<ProgressCancelable, ICommand?>(nameof(CancelCommand), null);

    public string Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public ICommand? PauseCommand
    {
        get => GetValue(PauseCommandProperty);
        set => SetValue(PauseCommandProperty, value);
    }

    public ICommand? ResumeCommand
    {
        get => GetValue(ResumeCommandProperty);
        set => SetValue(ResumeCommandProperty, value);
    }

    public ICommand? CancelCommand
    {
        get => GetValue(CancelCommandProperty);
        set => SetValue(CancelCommandProperty, value);
    }

    public int MinValue
    {
        get => GetValue(MinValueProperty);
        set => SetValue(MinValueProperty, value);
    }


    public int MaxValue
    {
        get => GetValue(MaxValueProperty);
        set => SetValue(MaxValueProperty, value);
    }

    public int Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }



    public ProgressCancelable()
    {
        InitializeComponent();

        this.WhenAnyValue(x => x.Value)
            .ObserveOn(AvaloniaScheduler.Instance)
            .Subscribe(_ => CreateText());

        this.WhenAnyValue(x => x.MaxValue)
            .ObserveOn(AvaloniaScheduler.Instance)
            .Subscribe(_ => CreateText());

    }

    private string CreateText() //TODO : prévoir enum pour text : rien, element, temps restant, element et temp restant
    {
        if (Value == 0 && MaxValue == 0)
            return "";

        string temp = Value + " / " + MaxValue;

        Text = temp;

        return temp;
    }

    
}