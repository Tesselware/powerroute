using System.Windows;
using PowerRoute.Core.Models;

namespace PowerRoute.App;

public partial class SwitchPreviewWindow : Window
{
    public SwitchPreviewWindow(PowerPlanInfo currentPlan, PowerPlanInfo targetPlan, string reason)
    {
        InitializeComponent();
        CurrentPlanText.Text = currentPlan.Name;
        TargetPlanText.Text = targetPlan.Name;
        TargetPlanIdText.Text = $"GUID: {targetPlan.Id}";
        ReasonText.Text = reason;
    }

    private void ApplyButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }
}
