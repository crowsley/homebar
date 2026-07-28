using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using UserControl = System.Windows.Controls.UserControl;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace HomeBar.Controls;

public partial class NumericUpDown : UserControl
{
    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(int), typeof(NumericUpDown),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged));

    public static readonly DependencyProperty MinimumProperty =
        DependencyProperty.Register(nameof(Minimum), typeof(int), typeof(NumericUpDown),
            new PropertyMetadata(0, OnMinMaxChanged));

    public static readonly DependencyProperty MaximumProperty =
        DependencyProperty.Register(nameof(Maximum), typeof(int), typeof(NumericUpDown),
            new PropertyMetadata(100, OnMinMaxChanged));

    public static readonly DependencyProperty StepProperty =
        DependencyProperty.Register(nameof(Step), typeof(int), typeof(NumericUpDown),
            new PropertyMetadata(1));

    public event RoutedEventHandler? ValueChanged;

    private bool _updatingText;

    public int Value
    {
        get => (int)GetValue(ValueProperty);
        set => SetValue(ValueProperty, Math.Clamp(value, Minimum, Maximum));
    }

    public int Minimum
    {
        get => (int)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public int Maximum
    {
        get => (int)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public int Step
    {
        get => (int)GetValue(StepProperty);
        set => SetValue(StepProperty, value);
    }

    public NumericUpDown()
    {
        InitializeComponent();
        UpdateText();
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NumericUpDown control)
        {
            control.UpdateText();
            control.ValueChanged?.Invoke(control, new RoutedEventArgs());
        }
    }

    private static void OnMinMaxChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NumericUpDown control)
        {
            control.Value = Math.Clamp(control.Value, control.Minimum, control.Maximum);
        }
    }

    private void UpdateText()
    {
        if (_updatingText) return;
        _updatingText = true;
        ValueTextBox.Text = Value.ToString();
        _updatingText = false;
    }

    private void UpButton_Click(object sender, RoutedEventArgs e)
    {
        Value = Math.Clamp(Value + Step, Minimum, Maximum);
    }

    private void DownButton_Click(object sender, RoutedEventArgs e)
    {
        Value = Math.Clamp(Value - Step, Minimum, Maximum);
    }

    private void ValueTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_updatingText) return;
        if (int.TryParse(ValueTextBox.Text, out int parsed))
        {
            _updatingText = true;
            Value = Math.Clamp(parsed, Minimum, Maximum);
            _updatingText = false;
        }
    }

    private void ValueTextBox_LostFocus(object sender, RoutedEventArgs e)
    {
        UpdateText();
    }

    private void ValueTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            UpdateText();
            ValueTextBox.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
        }
    }

    private void NumericUpDown_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (e.Delta > 0)
            Value = Math.Clamp(Value + Step, Minimum, Maximum);
        else if (e.Delta < 0)
            Value = Math.Clamp(Value - Step, Minimum, Maximum);
        e.Handled = true;
    }
}
