using System;
using System.IO;
using System.Linq;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;

using SteamGuardDesktop.ViewModels;

namespace SteamGuardDesktop.Views
{
    /// <summary>
    /// Represents the principal application window.
    /// </summary>
    public sealed partial class MainWindow : Window
    {
        /// <summary>
        /// Initialises a new instance of the <see cref="MainWindow"/> class.
        /// </summary>
        public MainWindow()
        {
            InitializeComponent();

            TryLoadWindowIcon();

            Deactivated += OnWindowDeactivated;
            Closed += OnWindowClosed;
        }

        private void TryLoadWindowIcon()
        {
            try
            {
                var iconUri = new Uri("avares://SteamGuardDesktop/Assets/icon.ico");

                if (AssetLoader.Exists(iconUri))
                {
                    using Stream iconStream = AssetLoader.Open(iconUri);

                    Icon = new WindowIcon(iconStream);
                }
            }
            catch (Exception)
            {
                // No icon is fine — the window runs without one.
            }
        }

        private MainViewModel? ViewModel => DataContext as MainViewModel;

        private void OnRefreshCodeClick(object? sender, RoutedEventArgs arguments) => ViewModel?.RefreshCode();

        private void OnCopyCodeClick(object? sender, RoutedEventArgs arguments) => ViewModel?.CopyCode();

        private void OnRefreshConfirmationsClick(object? sender, RoutedEventArgs arguments)
            => ViewModel?.RefreshConfirmations();

        private void OnRemoveAccountClick(object? sender, RoutedEventArgs arguments)
            => ViewModel?.RemoveSelectedAccount();

        private void OnApproveClick(object? sender, RoutedEventArgs arguments)
            => ViewModel?.ApproveSelectedConfirmation();

        private void OnDenyClick(object? sender, RoutedEventArgs arguments)
            => ViewModel?.DenySelectedConfirmation();

        private void OnSaveAccountClick(object? sender, RoutedEventArgs arguments)
            => ViewModel?.SaveAccount();

        private void OnShowDetailsClick(object? sender, RoutedEventArgs arguments)
            => ViewModel?.LoadSelectedConfirmationDetails();

        private void OnToggleAccountVisibilityClick(object? sender, RoutedEventArgs arguments)
            => ViewModel?.ToggleAccountVisibility();

        private void OnToggleSecretVisibilityClick(object? sender, RoutedEventArgs arguments)
            => ViewModel?.AccountSetup.ToggleSecretVisibility();

        private void OnBeginSignInClick(object? sender, RoutedEventArgs arguments)
            => ViewModel?.Recovery.BeginSignIn();

        private void OnSubmitGuardCodeClick(object? sender, RoutedEventArgs arguments)
            => ViewModel?.Recovery.SubmitGuardCode();

        private void OnCompleteSignInClick(object? sender, RoutedEventArgs arguments)
            => ViewModel?.Recovery.CompleteSignIn();

        private void OnCheckAuthenticatorStatusClick(object? sender, RoutedEventArgs arguments)
            => ViewModel?.Recovery.RefreshAuthenticatorStatus();

        private void OnStartLostDeviceRecoveryClick(object? sender, RoutedEventArgs arguments)
            => ViewModel?.Recovery.StartLostDeviceRecovery();

        private void OnRemoveAuthenticatorClick(object? sender, RoutedEventArgs arguments)
            => ViewModel?.Recovery.RemoveAuthenticatorWithRevocationCode();

        private void OnEnrolAuthenticatorClick(object? sender, RoutedEventArgs arguments)
            => ViewModel?.Recovery.EnrolAuthenticator();

        private void OnFinalizeAuthenticatorClick(object? sender, RoutedEventArgs arguments)
            => ViewModel?.Recovery.FinalizeAuthenticator();

        private void OnRecoverLostDeviceClick(object? sender, RoutedEventArgs arguments)
            => ViewModel?.Recovery.RecoverLostDevice();

        private void OnSignOutClick(object? sender, RoutedEventArgs arguments)
            => ViewModel?.Recovery.SignOut();

        private void OnWindowDeactivated(object? sender, EventArgs arguments) => ViewModel?.HandleWindowDeactivated();

        private void OnWindowClosed(object? sender, EventArgs arguments) => ViewModel?.ShutDown();

        private void OnNavClick(object? sender, RoutedEventArgs arguments)
        {
            if (sender is not Control control || control.Tag is not string tag)
            {
                return;
            }

            Control? target = tag switch
            {
                "code" => this.FindControl<StackPanel>("CodeSection"),
                "confirmations" => this.FindControl<StackPanel>("ConfirmationsSection"),
                "settings" => this.FindControl<StackPanel>("SettingsSection"),
                "setup" => this.FindControl<StackPanel>("SetupSection"),
                "recovery" => this.FindControl<StackPanel>("RecoverySection"),
                _ => null
            };

            if (target is null)
            {
                return;
            }

            foreach (var nav in this.GetVisualDescendants().OfType<Button>())
            {
                if (nav.Classes.Contains("nav"))
                {
                    nav.Classes.Remove("active");
                }
            }

            if (control.Classes.Contains("nav"))
            {
                control.Classes.Add("active");
            }

            DispatcherTimer.RunOnce(() =>
            {
                var viewer = FindAncestorOfType<ScrollViewer>(target);

                if (viewer is not null)
                {
                    var point = target.TranslatePoint(new Point(0, 0), viewer);

                    if (point is not null)
                    {
                        viewer.Offset = new Vector(0, Math.Max(0, point.Value.Y - 12));
                    }
                }
            }, TimeSpan.FromMilliseconds(50));
        }

        private static ScrollViewer? FindAncestorOfType<T>(Visual? current)
            where T : Visual
        {
            Visual? node = current as Visual;

            while (node is not null)
            {
                if (node is ScrollViewer viewer)
                {
                    return viewer;
                }

                node = node.Parent as Visual;
            }

            return null;
        }
    }
}
