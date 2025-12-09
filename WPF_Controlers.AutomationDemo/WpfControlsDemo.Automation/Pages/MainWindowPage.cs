using System;
using System.Linq;
using System.Threading;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using NUnit.Framework;
using WpfControlsDemo.Automation.Helpers;

namespace WpfControlsDemo.Automation.Pages
{
    public class MainWindowPage
    {
        private readonly ApplicationManager _appManager;
        private readonly bool _ownsManager;

        // Default exe path - update if needed
        public const string DefaultExePath = @"C:\Users\prasanth.tikka\Downloads\wpf_controls_demo\WpfControlsDemo\bin\Debug\net6.0-windows\WpfControlsDemo.exe";

        public MainWindowPage()
        {
            _appManager = new ApplicationManager();
            _ownsManager = true;
        }

        // ctor for injected ApplicationManager; autoStart will start if manager has no running app
        public MainWindowPage(ApplicationManager appManager, bool autoStart = false)
        {
            _appManager = appManager ?? throw new ArgumentNullException(nameof(appManager));
            _ownsManager = false;
            if (autoStart && _appManager.App == null)
            {
                _appManager.StartApplication(DefaultExePath);
                Thread.Sleep(300);
            }
        }

        public void Start(string? exePath = null)
        {
            if (_appManager.App != null) return;
            var path = exePath ?? DefaultExePath;
            _appManager.StartApplication(path);
            Thread.Sleep(300);
        }

        public void Stop()
        {
            _appManager.CloseApplication();
        }

        private Window MainWindow => _appManager.App!.GetMainWindow(_appManager.Automation);

        private AutomationElement FindByAutomationId(string id) =>
            MainWindow.FindFirstDescendant(cf => cf.ByAutomationId(id));

        private TextBox TxtInput => FindByAutomationId("TxtInput").AsTextBox();
        private Button BtnSimple => FindByAutomationId("BtnSimple").AsButton();
        private Label LblStatus => FindByAutomationId("LblStatus").AsLabel();
        private AutomationElement CmbOptionsElement => FindByAutomationId("CmbOptions");
        private AutomationElement LstBoxElement => FindByAutomationId("LstBox");
        private AutomationElement ListViewElement => FindByAutomationId("ListViewSimple");
        private AutomationElement DataGridElement => FindByAutomationId("DataGridSample");
        private AutomationElement TreeElement => FindByAutomationId("TreeSample");
        private Button BtnShowDialog => FindByAutomationId("BtnShowDialog").AsButton();
        private AutomationElement MenuFileOpenElement => FindByAutomationId("MenuFileOpen");
        private AutomationElement MenuHelpAboutElement => FindByAutomationId("MenuHelpAbout");

        // Actions
        public void Action_ClickSimpleButton() => BtnSimple.Invoke();
        public void Action_EnterText(string text) { TxtInput.Focus(); TxtInput.Text = string.Empty; TxtInput.Enter(text); }
        public void Action_SelectComboOption(string optionText)
        {
            var combo = CmbOptionsElement.AsComboBox();
            if (combo == null) throw new InvalidOperationException("ComboBox not found");
            combo.Expand();
            Thread.Sleep(150);
            var items = combo.FindAllDescendants(cf => cf.ByControlType(ControlType.ListItem));
            var item = items.FirstOrDefault(i => string.Equals(i.Properties.Name.ValueOrDefault, optionText, StringComparison.OrdinalIgnoreCase));
            if (item == null) item = items.FirstOrDefault(i => (i.Name ?? "").Contains(optionText, StringComparison.OrdinalIgnoreCase));
            if (item == null) throw new InvalidOperationException($"Combo option '{optionText}' not found");
            item.Patterns.SelectionItem.Pattern.Select();
            Thread.Sleep(100);
            combo.Collapse();
        }
        public void Action_SelectListBoxItem(int index)
        {
            var items = LstBoxElement.FindAllDescendants(cf => cf.ByControlType(ControlType.ListItem));
            if (index < 0 || index >= items.Length) throw new IndexOutOfRangeException();
            items[index].Patterns.SelectionItem.Pattern.Select();
        }
        public void Action_ExpandRootNode()
        {
            var roots = TreeElement.FindAllDescendants(cf => cf.ByControlType(ControlType.TreeItem));
            var root = roots.FirstOrDefault();
            if (root == null) throw new InvalidOperationException("Tree root not found");
            root.AsTreeItem().Expand();
            Thread.Sleep(200);
        }
        public void Action_OpenDialog() => BtnShowDialog.Invoke();
        public void Action_ClickMenuFileOpen() { var m = MenuFileOpenElement?.AsMenuItem(); if (m==null) throw new InvalidOperationException(); m.Invoke(); }
        public void Action_ClickMenuHelpAbout() { var m = MenuHelpAboutElement?.AsMenuItem(); if (m==null) throw new InvalidOperationException(); m.Invoke(); }

        // Verifications (explicit NUnit.Assert to avoid conflicts)
        public void Verify_StatusContains(string expectedSubstring)
        {
            Thread.Sleep(200);
            var actual = LblStatus.Text ?? LblStatus.Name ?? string.Empty;
            Assert.That(actual, Does.Contain(expectedSubstring), $"Expected status to contain '{expectedSubstring}' but was '{actual}'.");
        }

        public void Verify_TextBoxContains(string expected)
        {
            Thread.Sleep(100);
            var actual = TxtInput.Text ?? TxtInput.Name ?? string.Empty;
            Assert.That(actual, Does.Contain(expected), $"Expected textbox to contain '{expected}' but was '{actual}'.");
        }

        public void Verify_ComboSelectionIs(string expectedOption)
        {
            Thread.Sleep(100);
            var combo = CmbOptionsElement.AsComboBox();
            Assert.That(combo, Is.Not.Null, "ComboBox not found");

            var selected = combo.SelectedItem;
            Assert.That(selected, Is.Not.Null, "Combo has no selected item");

            var selectedName = selected.Properties.Name.ValueOrDefault ?? selected.Name ?? string.Empty;
            Assert.That(selectedName, Is.EqualTo(expectedOption), $"Expected selected combo item to be '{expectedOption}' but was '{selectedName}'.");
        }

        public void Verify_ListBoxCountAndSelected(int expectedCount, int expectedSelectedIndex)
        {
            var items = LstBoxElement.FindAllDescendants(cf => cf.ByControlType(ControlType.ListItem));
            Assert.That(items.Length, Is.EqualTo(expectedCount), $"Expected listbox item count {expectedCount} but was {items.Length}.");

            Assert.That(expectedSelectedIndex, Is.InRange(0, items.Length - 1),
                $"Expected selected index to be in range [0, {items.Length - 1}] but was {expectedSelectedIndex}.");

            bool isSelected = items[expectedSelectedIndex].Patterns.SelectionItem.Pattern.IsSelected;
            Assert.That(isSelected, Is.True, $"Expected item at index {expectedSelectedIndex} to be selected.");
        }

        public void Verify_ListViewContains(params string[] expectedNames)
        {
            var rows = ListViewElement.FindAllDescendants(
         cf => cf.ByControlType(ControlType.DataItem)
     );
            Assert.That(rows.Length, Is.EqualTo(expectedNames.Length),
                $"Expected {expectedNames.Length} rows in listview but found {rows.Length}.");

            for (int i = 0; i < expectedNames.Length; i++)
            {
                var textElement = rows[i].FindFirstDescendant(
           cf => cf.ByControlType(ControlType.Text)
       );

               

                string actualText = textElement.Properties.Name.ValueOrDefault ?? "";
                Assert.That(actualText, Is.EqualTo(expectedNames[i]),
                    $"Expected row {i} to contain '{expectedNames[i]}' but was '{actualText}'.");
            }
        }

        public void Verify_DataGridRowCountAndCheckbox(int expectedRows, int checkRowIndex, bool expectedChecked)
        {
            var rows = DataGridElement.FindAllDescendants(
                cf => cf.ByControlType(ControlType.DataItem).Or(cf.ByControlType(ControlType.ListItem)));
            Assert.That(rows.Length, Is.EqualTo(expectedRows), $"Expected {expectedRows} rows in datagrid but found {rows.Length}.");

            Assert.That(checkRowIndex, Is.InRange(0, rows.Length - 1),
                $"checkRowIndex must be in range [0, {rows.Length - 1}] but was {checkRowIndex}.");

            var row = rows[checkRowIndex];
            var cbEl = row.FindFirstDescendant(cf => cf.ByControlType(ControlType.CheckBox));
            if (cbEl != null)
            {
                var cb = cbEl.AsCheckBox();
                var isChecked = cb.IsChecked == true;
                Assert.That(isChecked, Is.EqualTo(expectedChecked),
                    $"Expected checkbox at row {checkRowIndex} to be {expectedChecked} but was {isChecked}.");
            }
            else
            {
                var txt = row.Properties.Name.ValueOrDefault ?? row.Name ?? string.Empty;
                // compare textual representation of expectedChecked ignoring case
                Assert.That(txt, Does.Contain(expectedChecked.ToString()).IgnoreCase,
                    $"Expected row text to contain '{expectedChecked}' but was '{txt}'.");
            }
        }

        public void Verify_TreeHasChildNode(string parentNodeText, string   childNodeText)
        {
            var all = TreeElement.FindAllDescendants(cf => cf.ByControlType(ControlType.TreeItem));
            var parent = all.FirstOrDefault(t => (t.Properties.Name.ValueOrDefault ?? t.Name ?? string.Empty).Contains(parentNodeText));
            Assert.That(parent, Is.Not.Null, $"Parent '{parentNodeText}' not found");

            parent.AsTreeItem().Expand();
            Thread.Sleep(200);

            var child = parent.FindFirstDescendant(cf => cf.ByControlType(ControlType.TreeItem).And(cf.ByName(childNodeText)));
            Assert.That(child, Is.Not.Null, $"Child '{childNodeText}' not found under parent '{parentNodeText}'.");
        }

        public void Verify_ModalDialogAppearsAndClose(string dialogTitleContains = "Modal Dialog")
        {
            Thread.Sleep(300);
            var windows = _appManager.App!.GetAllTopLevelWindows(_appManager.Automation);
            var modal = windows.FirstOrDefault(w => !string.IsNullOrEmpty(w.Title) && w.Title.Contains(dialogTitleContains));
            Assert.That(modal, Is.Not.Null, $"Modal containing '{dialogTitleContains}' not found");

            modal.Close();
        }

        public void Verify_MenuFileOpenShowsMessageBoxAndClose()
        {
            Thread.Sleep(300);
            var windows = _appManager.App!.GetAllTopLevelWindows(_appManager.Automation);
            var msg = windows.FirstOrDefault(w => !string.IsNullOrEmpty(w.Title) && (w.Title.Contains("Menu") || w.Title.Contains("Open")));
            Assert.That(msg, Is.Not.Null, "Open messagebox not found");

            var ok = msg.FindFirstDescendant(cf => cf.ByControlType(ControlType.Button))?.AsButton();
            Assert.That(ok, Is.Not.Null, "OK button on Open messagebox not found");
            ok?.Invoke();
        }

        public void Verify_MenuHelpAboutShowsMessageBoxAndClose()
        {
            Thread.Sleep(300);
            var windows = _appManager.App!.GetAllTopLevelWindows(_appManager.Automation);
            var msg = windows.FirstOrDefault(w => !string.IsNullOrEmpty(w.Title) && w.Title.Contains("About"));
            Assert.That(msg, Is.Not.Null, "About messagebox not found");

            var ok = msg.FindFirstDescendant(cf => cf.ByControlType(ControlType.Button))?.AsButton();
            Assert.That(ok, Is.Not.Null, "OK button on About messagebox not found");
            ok?.Invoke();
        }

        public string? CaptureScreenshot(string folder="Screenshots") => _appManager.CaptureMainWindowScreenshot(folder);
    }
}
