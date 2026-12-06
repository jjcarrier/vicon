using LibDP100;
using PowerSupplyApp.TUI;
using Spectre.Console;

namespace PowerSupplyApp
{
    internal partial class Program
    {
        // The theme that is actively being applied to the TUI.
        private static ColorTheme theme = ColorThemes.Classic;

        // The scheme that is actively being applied to the TUI.
        private static ColorScheme scheme = ColorThemes.Classic.Normal;

        // The current view mode of the TUI.
        private static ViewMode ViewMode { get; set; } = ViewMode.Normal;

        private static readonly NumericDataString voltageEntry = new(6, 3);
        private static readonly NumericDataString voltageActive = new(6, 3);
        private static readonly NumericDataString voltageLimit = new(6, 3);

        private static readonly NumericDataString currentEntry = new(6, 3);
        private static readonly NumericDataString currentActive = new(6, 3);
        private static readonly NumericDataString currentLimit = new(6, 3);

        private static readonly NumericDataString powerActive = new(6, 2);
        private static readonly NumericDataString powerLimit = new(6, 1);

        private static readonly NumericDataString tempActive = new(6, 1);
        private static readonly NumericDataString tempLimit = new(5);

        private static readonly NumericDataString voltageUsb = new(6, 3);
        private static readonly NumericDataString voltageMax = new(6, 3);
        private static readonly NumericDataString voltageInput = new(6, 3);

        private static bool Faulted
        {
            get { return faulted; }
            set
            {
                faulted = value;
                if (faulted)
                {
                    scheme = theme.Faulted;
                }
                else if (ControlsLocked)
                {
                    scheme = theme.Locked;
                }
                else
                {
                    scheme = theme.Normal;
                }
            }
        }

        private static bool ControlsLocked
        {
            get { return controlsLocked; }
            set
            {
                controlsLocked = value;
                if (faulted)
                {
                    scheme = theme.Faulted;
                }
                else if (ControlsLocked)
                {
                    scheme = theme.Locked;
                }
                else
                {
                    scheme = theme.Normal;
                }
            }
        }

        private static bool faulted = false;
        private static bool controlsLocked = false;
        private static bool altBufferState = false;

        private static bool ShowTuiHelpFooter => !settings.HideTuiHelpFooter;

        /// <summary>
        /// Write the ANSI sequence to enter the alternate screen buffer.
        /// </summary>
        private static void EnterAlternateScreenBuffer()
        {
            // Hide cursor.
            Console.Write($"{(char)27}[?25l");
            if (!interactiveMode || altBufferState)
                return;

            // Enter alt-screen buffer.
            Console.Write($"{(char)27}[?1049h");
            altBufferState = true;
        }

        /// <summary>
        /// Write the ANSI sequence to exit the alternate screen buffer.
        /// </summary>
        private static void ExitAlternateScreenBuffer()
        {
            if (!interactiveMode || !altBufferState)
                return;

            // Exit alt-screen buffer and show cursor.
            Console.Write($"{(char)27}[?1049l");
            Console.Write($"{(char)27}[?25h");
            altBufferState = false;
        }

        /// <summary>
        /// Shows a warning message.
        /// </summary>
        /// <param name="message">The message to show.</param>
        private static void ShowWarning(string message)
        {
            AnsiConsole.Write(new Markup($"[yellow]WARNING[/] {message}{Environment.NewLine}"));
        }

        /// <summary>
        /// Shows an error message.
        /// </summary>
        /// <param name="message">The message to show.</param>
        private static void ShowError(string message)
        {
            AnsiConsole.Write(new Markup($"[white on darkred] ERROR [/] {message}{Environment.NewLine}"));
        }

        /// <summary>
        /// Shows the differences between the device and stored configuration.
        /// </summary>
        /// <param name="supply">The device.</param>
        /// <param name="config">The stored configuration.</param>
        /// <returns>The number of differences detected.</returns>
        private static int ShowDifferences(PowerSupply supply, ConfiguredState config)
        {
            int AddDiff(Table table, string scope, string name, object deviceValue, object configValue)
            {
                if (!Equals(deviceValue, configValue))
                {
                    table.AddRow(
                        scope?.ToString() ?? "",
                        name?.ToString() ?? "",
                        deviceValue?.ToString() ?? "",
                        configValue?.ToString() ?? ""
                    );
                    return 1;
                }

                return 0;
            }

            var diffTable = new Table();
            diffTable.AddColumn(new TableColumn(new Markup("[white]Scope[/]")).Centered());
            diffTable.AddColumn(new TableColumn(new Markup("[white]Parameter[/]")).Centered());
            diffTable.AddColumn(new TableColumn(new Markup("[white]Device[/]")).Centered());
            diffTable.AddColumn(new TableColumn(new Markup("[white]Config[/]")).Centered());
            int diffCount = 0;
            diffCount += AddDiff(diffTable, "System", "OPP (W)", $"{supply.SystemParams.OPP / 10.0:0.0}", $"{config.SystemParams.OPP / 10.0:0.0}");
            diffCount += AddDiff(diffTable, "System", "OTP (C)", $"{supply.SystemParams.OTP}", $"{config.SystemParams.OTP}");
            diffCount += AddDiff(diffTable, "System", "RPP", $"{supply.SystemParams.RPP}", $"{config.SystemParams.RPP}");
            diffCount += AddDiff(diffTable, "System", "AutoOn", $"{supply.SystemParams.AutoOn}", $"{config.SystemParams.AutoOn}");
            diffCount += AddDiff(diffTable, "System", "Backlight", $"{supply.SystemParams.Backlight}", $"{config.SystemParams.Backlight}");
            diffCount += AddDiff(diffTable, "System", "Volume", $"{supply.SystemParams.Volume}", $"{config.SystemParams.Volume}");

            for (int i = 0; i < supply.Presets.Length; i++)
            {
                var devPreset = supply.Presets[i];
                string cfgVoltage = "--";
                string cfgOvp = "--";
                string cfgCurrent = "--";
                string cfgOcp = "--";

                if (i < config.Presets.Count)
                {
                    cfgVoltage = $"{config.Presets[i].Voltage / 1000.0,6:0.000}";
                    cfgOvp = $"{config.Presets[i].OVP / 1000.0,6:0.000}";
                    cfgCurrent = $"{config.Presets[i].Current / 1000.0,6:0.000}";
                    cfgOcp = $"{config.Presets[i].OCP / 1000.0,6:0.000}";
                }
                diffCount += AddDiff(diffTable, $"Preset {i}", "Voltage (V)", $"{devPreset.Voltage / 1000.0,6:0.000}", cfgVoltage);
                diffCount += AddDiff(diffTable, $"Preset {i}", "OVP (V)", $"{devPreset.OVP / 1000.0,6:0.000}", cfgOvp);
                diffCount += AddDiff(diffTable, $"Preset {i}", "Current (A)", $"{devPreset.Current / 1000.0,6:0.000}", cfgCurrent);
                diffCount += AddDiff(diffTable, $"Preset {i}", "OCP (A)", $"{devPreset.OCP / 1000.0,6:0.000}", cfgOcp);
            }

            if (diffCount != 0)
            {
                AnsiConsole.Write(diffTable);
            }

            return diffCount;
        }

        /// <summary>
        /// Shows the configuration for system parameters and presets.
        /// </summary>
        /// <param name="sysParams">The system parameters.</param>
        /// <param name="presets">The presets.</param>
        private static void ShowConfiguration(PowerSupplySystemParams sysParams, PowerSupplySetpoint[] presets)
        {
            var sysParamTable = new Table();
            var presetsTable = new Table();

            sysParamTable.AddColumn(new TableColumn(new Markup("[white]OPP (W)[/]")).Centered());
            sysParamTable.AddColumn(new TableColumn(new Markup("[white]OTP (C)[/]")).Centered());
            sysParamTable.AddColumn(new TableColumn(new Markup("[white]RPP[/]")).Centered());
            sysParamTable.AddColumn(new TableColumn(new Markup("[white]Auto-ON[/]")).Centered());
            sysParamTable.AddColumn(new TableColumn(new Markup("[white]Backlight[/]")).Centered());
            sysParamTable.AddColumn(new TableColumn(new Markup("[white]Volume[/]")).Centered());

            sysParamTable.AddRow(
                $"{sysParams.OPP / 10.0:0.0}",
                $"{sysParams.OTP}",
                sysParams.RPP.ToString(),
                sysParams.AutoOn.ToString(),
                sysParams.Backlight.ToString(),
                sysParams.Volume.ToString());

            presetsTable.AddColumn(new TableColumn(new Markup("[white]Preset[/]")).Centered());
            presetsTable.AddColumn(new TableColumn(new Markup("[white]Voltage (V)[/]")).Centered());
            presetsTable.AddColumn(new TableColumn(new Markup("[white]OVP (V)[/]")).Centered());
            presetsTable.AddColumn(new TableColumn(new Markup("[white]Current (A)[/]")).Centered());
            presetsTable.AddColumn(new TableColumn(new Markup("[white]OCP (A)[/]")).Centered());

            foreach (var preset in presets)
            {
                presetsTable.AddRow(
                    preset.GetIndex().ToString(),
                    $"{preset.Voltage / 1000.0,6:0.000}",
                    $"{preset.OVP / 1000.0,6:0.000}",
                    $"{preset.Current / 1000.0,6:0.000}",
                    $"{preset.OCP / 1000.0,6:0.000}");
            }

            AnsiConsole.Write(sysParamTable);
            AnsiConsole.Write(presetsTable);
        }

        /// <summary>
        /// Gets the Grid for the device information.
        /// </summary>
        /// <param name="info">Power supply device information.</param>
        /// <returns>The Grid containing the device information.</returns>
        private static Grid GetDeviceInfoGrid(PowerSupplyInfo info)
        {
            var grid = new Grid()
                .AddColumns(2)
                .AddRow(new Markup("[blue]Device[/]"), new Markup(info.Type))
                .AddRow(new Markup("[blue]Serial Num[/]"), new Markup(info.SerialNumber))
                .AddRow(new Markup("[blue]HW Version[/]"), new Markup(info.HardwareVersion))
                .AddRow(new Markup("[blue]SW Version[/]"), new Markup(info.SoftwareVersion))
                .AddRow(new Markup("[blue]SW State[/]"), new Markup(info.SoftwareState));

            if (!string.IsNullOrWhiteSpace(info.Alias))
            {
                grid.AddRow(new Markup("[blue]Alias[/]"), new Markup(info.Alias));
            }

            return grid;
        }

        /// <summary>
        /// Gets the Table for the notices.
        /// </summary>
        /// <param name="title">The title of the notice table.</param>
        /// <param name="notices">The list of notices.</param>
        /// <returns>The Table containing the notices.</returns>
        public static Table GetNoticesTable(string title, List<Notice> notices)
        {
            var table = new Table();
            table.Title($" {title} ", new Style(foreground: Color.Black, background: Color.Yellow));
            table.AddColumn("ID");
            table.AddColumn("Severity");
            table.AddColumn("Type");
            table.AddColumn("Applied In");
            table.AddColumn("Message");
            foreach (var n in notices)
            {
                table.AddRow(n.Id, n.Severity, n.Type, n.Version, n.Message);
            }
            return table;
        }

        /// <summary>
        /// Gets the Grid for the user controls.
        /// </summary>
        /// <returns>The Grid containing the user controls.</returns>
        private static Grid GetControlsGrid()
        {
            return new Grid()
                .AddColumn(new GridColumn().RightAligned())
                .AddColumn()
                .AddRow(new Markup("[blue]`[/]/[blue]~[/]"), new Markup("Output TOGGLE"))
                .AddRow(new Markup("[blue]=[/]/[blue]+[/]"), new Markup("Output ON"))
                .AddRow(new Markup("[blue]-[/]/[blue]_[/]"), new Markup("Output OFF (Fault Reset)"))
                .AddRow(new Markup("[blue]w[/]/[blue]W[/]"), new Markup("Increment Millivolts (x1/x10)"))
                .AddRow(new Markup("[blue]v[/]/[blue]V[/]"), new Markup("Decrement Millivolts (x1/x10)"))
                .AddRow(new Markup("[blue]d[/]/[blue]D[/]"), new Markup("Increment Milliamps (x1/x10)"))
                .AddRow(new Markup("[blue]a[/]/[blue]A[/]"), new Markup("Decrement Milliamps (x1/x10)"))
                .AddRow(new Markup("[blue]0[/]-[blue]9[/]"), new Markup("Preset Selection"))
                .AddRow(new Markup("[blue]Alt[/] + [blue]0[/]-[blue]9[/]"), new Markup("Alter/Store Current Setpoints to Preset"))
                .AddRow(new Markup("[blue]↑[/]/[blue]↓[/]/[blue]←[/]/[blue]→[/]"), new Markup("Entry Navigation"))
                .AddRow(new Markup("[blue]Shift[/] + [blue]↑[/]/[blue]↓[/]"), new Markup("Digit Modification"))
                .AddRow(new Markup("[blue]Control[/] + [blue]Shift[/] + [blue]L[/]"), new Markup("Lock/Unlock Device Controls"))
                .AddRow(new Markup("[blue]i[/]/[blue]I[/]"), new Markup("Device Information"))
                .AddRow(new Markup("[blue]q[/]/[blue]Q[/]"), new Markup("Quit Application"))
                .AddRow(new Markup("[blue]/[/]/[blue]?[/]"), new Markup("Show Controls"));
        }

        /// <summary>
        /// Generate bar charts for indicating the percent load for voltage and current.
        /// This offers at-a-glance feedback to the user how close the device is to the output
        /// limits which may either result in regulation mode changes, or tripping fault
        /// protection logic.
        /// </summary>
        /// <param name="supply">The power supply instance.</param>
        /// <param name="activeState">The current state information of the device.</param>
        /// <returns>The <see cref="Grid"/> for the bar chart.</returns>
        private static Grid GetBarChartGrid(PowerSupply supply, PowerSupplyActiveState activeState)
        {
            int vo_limit = (activeState.VoltageOutputMax > supply.Presets[supply.Output.Preset].OVP) ?
                supply.Presets[supply.Output.Preset].OVP : activeState.VoltageOutputMax;
            int io_limit = supply.Presets[supply.Output.Preset].OCP;
            var width = OperatingSystem.IsMacOS() ?
                (Console.WindowWidth - 4) :
                (Console.WindowWidth - 3);
            double vLoad = (double)activeState.Voltage / vo_limit;
            double iLoad = (double)activeState.Current / io_limit;

            return new Grid()
                .AddColumns(2)
                .Centered()
                .AddRow(new Markup("V", scheme.RowHeader), ProgressBar.GetMarkup(vLoad, width - 1, scheme.Bar))
                .AddRow(new Markup("I", scheme.RowHeader), ProgressBar.GetMarkup(iLoad, width - 1, scheme.Bar));
        }

        /// <summary>
        /// Gets the grid object for displaying the preset selection.
        /// </summary>
        /// <param name="preset">The currently selected preset index.</param>
        /// <returns>The <see cref="Grid"/> for the preset selection.</returns>
        private static Grid GetPresetGrid(int preset)
        {
            Markup[] presetText =
            [
                new(" 0 ", scheme.Preset),
                new(" 1 ", scheme.Preset),
                new(" 2 ", scheme.Preset),
                new(" 3 ", scheme.Preset),
                new(" 4 ", scheme.Preset),
                new(" 5 ", scheme.Preset),
                new(" 6 ", scheme.Preset),
                new(" 7 ", scheme.Preset),
                new(" 8 ", scheme.Preset),
                new(" 9 ", scheme.Preset)
            ];

            presetText[preset] = new Markup($" {preset} ", scheme.PresetSelected);

            return new Grid()
                .AddColumns(10)
                .AddRow(presetText[0],
                        presetText[1],
                        presetText[2],
                        presetText[3],
                        presetText[4],
                        presetText[5],
                        presetText[6],
                        presetText[7],
                        presetText[8],
                        presetText[9]);
        }

        private static Markup GetOutputModeMarkup(PowerSupplyOutputMode mode)
        {
            Markup markup;
            string? text = Enum.GetName(typeof(PowerSupplyOutputMode), mode);

            switch (mode)
            {
                case PowerSupplyOutputMode.OFF:
                    markup = new Markup($"   {text}", scheme.OffMode);
                    break;

                case PowerSupplyOutputMode.CC:
                case PowerSupplyOutputMode.CV:
                    markup = new Markup($"  {text}  ", scheme.ControlMode);
                    break;

                case PowerSupplyOutputMode.NoInput:
                case PowerSupplyOutputMode.Invalid:
                default:
                    markup = new Markup($" {text} ", scheme.FaultMessage);
                    break;
            }

            return markup;
        }

        private static Markup GetLockStatusMarkup()
        {
            Markup lockStatus =
                wavegenMode ? new Markup(" AWG ", scheme.UserControl) :
                ControlsLocked ? new Markup(" LOCKED ", scheme.UserControl) :
                    new Markup("        ", new Style(null, null));

            return lockStatus;
        }

        /// <summary>
        /// Gets the markup text for displaying the fault status.
        /// </summary>
        /// <param name="status">The fault status.</param>
        /// <returns>The <see cref="Markup"/> for the specified fault status.</returns>
        private static Markup GetFaultStatusMarkup(PowerSupplyFaultStatus status)
        {
            Markup faultStatus;

            switch (status)
            {
                case PowerSupplyFaultStatus.OK:
                    faultStatus = new Markup("", new Style(Color.White, null));
                    break;

                case PowerSupplyFaultStatus.OCP:
                case PowerSupplyFaultStatus.OVP:
                case PowerSupplyFaultStatus.OPP:
                case PowerSupplyFaultStatus.OTP:
                case PowerSupplyFaultStatus.UVP:
                case PowerSupplyFaultStatus.REP:
                case PowerSupplyFaultStatus.Invalid:
                default:
                    string? text = Enum.GetName(typeof(PowerSupplyFaultStatus), status);
                    faultStatus = new Markup($" {text} ", scheme.FaultMessage);
                    break;
            }

            return faultStatus;
        }

        /// <summary>
        /// Gets the data table. This table is responsible for providing the data regularly viewed by the user.
        /// Note that this method is intended to be called in the power supply event handler that is processed
        /// in a thread at regular intervals of 1ms. Some considerations for execution speed should be made
        /// when adding logic to this routine as it may impact the perceived performance of the UI.
        /// </summary>
        /// <param name="supply">The power supply instance.</param>
        /// <param name="setpoint">The current setpoint data.</param>
        /// <param name="system">The current system data.</param>
        /// <param name="active">The current active data.</param>
        /// <returns>The data <see cref="Table"/> containing the key power supply data.</returns>
        private static Table GetDataTable(PowerSupply supply, PowerSupplySetpoint setpoint, PowerSupplySystemParams system, PowerSupplyActiveState active)
        {
            const string voidDataString = "----";
            const int numDataRows = 8;
            const int numSeparatorRows = 4;
            const int numHeaderFooterRows = 1;
            int numExtraRows = ShowTuiHelpFooter ? 5 : 4; // Preset, 1x Empty, V-Row, I-Row, optional Help Row
            int totalRows = numDataRows + numSeparatorRows + numHeaderFooterRows + numExtraRows;
            int rowIndex = 0;
            int h = Console.BufferHeight;

            Faulted = active.FaultStatus != PowerSupplyFaultStatus.OK;

            bool ovpModified = setpoint.OVP != supply.Presets[supply.Output.Preset].OVP;
            bool ocpModified = setpoint.OCP != supply.Presets[supply.Output.Preset].OCP;
            bool oppModified = system.OPP != supply.SystemParams.OPP;
            bool otpModified = system.OTP != supply.SystemParams.OTP;

            voltageEntry.UpdateValue(setpoint.Voltage);
            voltageEntry.Selected = (selectedRow == rowIndex++);
            voltageEntry.SelectedDigitIndex = selectedCol;

            currentEntry.UpdateValue(setpoint.Current);
            currentEntry.Selected = (selectedRow == rowIndex++);
            currentEntry.SelectedDigitIndex = selectedCol;

            voltageActive.UpdateValue(active.Voltage);
            currentActive.UpdateValue(active.Current);
            powerActive.UpdateValue((ushort)(active.Voltage * active.Current / 10000));
            tempActive.UpdateValue(active.Temperature1);

            voltageLimit.UpdateValue(setpoint.OVP);
            voltageLimit.Selected = (selectedRow == rowIndex++);
            voltageLimit.SelectedDigitIndex = selectedCol;
            voltageLimit.Modified = ovpModified;

            currentLimit.UpdateValue(setpoint.OCP);
            currentLimit.Selected = (selectedRow == rowIndex++);
            currentLimit.SelectedDigitIndex = selectedCol;
            currentLimit.Modified = ocpModified;

            powerLimit.UpdateValue(system.OPP);
            powerLimit.Selected = (selectedRow == rowIndex++);
            powerLimit.SelectedDigitIndex = selectedCol;
            powerLimit.Modified = oppModified;

            tempLimit.UpdateValue(system.OTP);
            tempLimit.Selected = (selectedRow == rowIndex++);
            tempLimit.SelectedDigitIndex = selectedCol;
            tempLimit.Modified = otpModified;

            voltageUsb.UpdateValue(active.VoltageUsb5V);
            voltageMax.UpdateValue(active.VoltageOutputMax);
            voltageInput.UpdateValue(active.VoltageInput);

            Table tab = new Table()
                .Centered()
                .AddColumn(
                    new TableColumn(GetFaultStatusMarkup(active.FaultStatus))
                        .RightAligned())
                .AddColumn(
                    new TableColumn(new Markup("Setpoint", scheme.ColumnHeader))
                        .Centered())
                .AddColumn(
                    new TableColumn(new Markup(" Limit", scheme.ColumnHeader))
                        .Centered())
                .AddColumn(
                    new TableColumn(new Markup("Actual", scheme.ColumnHeader))
                        .Centered())
                .AddColumn(
                    new TableColumn(GetLockStatusMarkup())
                        .Alignment(Justify.Left))
                .AddRow(
                    new Markup("Voltage", scheme.RowHeader),
                    new Markup(voltageEntry.ToMarkupString(), scheme.NumericData),
                    new Markup(voltageLimit.ToMarkupString(), scheme.NumericData),
                    new Markup(voltageActive.ToMarkupString(), scheme.NumericData),
                    new Markup("V", scheme.Units))
                .AddRow(
                    new Markup("Current", scheme.RowHeader),
                    new Markup(currentEntry.ToMarkupString(), scheme.NumericData),
                    new Markup(currentLimit.ToMarkupString(), scheme.NumericData),
                    new Markup(currentActive.ToMarkupString(), scheme.NumericData),
                    new Markup("A", scheme.Units))
                .AddRow(
                    new Markup("Power", scheme.RowHeader),
                    new Markup(voidDataString, scheme.VoidData),
                    new Markup(powerLimit.ToMarkupString(), scheme.NumericData),
                    new Markup(powerActive.ToMarkupString(), scheme.NumericData),
                    new Markup("W", scheme.Units))
                .AddRow(
                    new Markup("Temp", scheme.RowHeader),
                    new Markup(voidDataString, scheme.VoidData),
                    new Markup($"{tempLimit.ToMarkupString()}.", scheme.NumericData),
                    new Markup(tempActive.ToMarkupString(), scheme.NumericData),
                    new Markup("C", scheme.Units))
                .AddRow(
                    new Markup("V[[usb]]", scheme.RowHeader),
                    new Markup(voidDataString, scheme.VoidData),
                    new Markup(voidDataString, scheme.VoidData),
                    new Markup(voltageUsb.ToMarkupString(), scheme.NumericData),
                    new Markup("V", scheme.Units))
                .AddRow(
                    new Markup("V[[max]]", scheme.RowHeader),
                    new Markup(voidDataString, scheme.VoidData),
                    new Markup(voidDataString, scheme.VoidData),
                    new Markup(voltageMax.ToMarkupString(), scheme.NumericData),
                    new Markup("V", scheme.Units))
                .AddRow(
                    new Markup("V[[in]]", scheme.RowHeader),
                    new Markup(voidDataString, scheme.VoidData),
                    new Markup(voidDataString, scheme.VoidData),
                    new Markup(voltageInput.ToMarkupString(), scheme.NumericData),
                    new Markup("V", scheme.Units))
                .AddRow(
                    new Markup("Mode", scheme.RowHeader),
                    new Markup(voidDataString, scheme.VoidData),
                    new Markup(voidDataString, scheme.VoidData),
                    GetOutputModeMarkup(active.OutputMode),
                    new Text(""))
                .Expand()
                .Border(TableBorder.Horizontal)
                .BorderStyle(scheme.TableAccent);

            for (int i = 0; i < h - totalRows; i++)
            {
                tab.AddEmptyRow();
            }

            return tab;
        }

        /// <summary>
        /// Gets the controls panel.
        /// </summary>
        /// <returns>The panel providing user controls information.</returns>
        private static Panel GetControlsPanel()
        {
            return new Panel(
                    Align.Center(GetControlsGrid().Expand(),
                        VerticalAlignment.Middle))
                .Header("[blue] Controls[/] [grey](Press Any Key To Return) [/]")
                .BorderColor(Color.Grey)
                .Expand();
        }

        /// <summary>
        /// Gets the device information panel.
        /// </summary>
        /// <param name="supply">The supply instance.</param>
        /// <returns>The panel providing device information.</returns>
        private static Panel GetDeviceInfoPanel(PowerSupply supply)
        {
            return new Panel(
                    Align.Center(GetDeviceInfoGrid(supply.Device).Expand(),
                        VerticalAlignment.Middle))
                .Header("[blue] Device Info[/] [grey](Press Any Key To Return) [/]")
                .BorderColor(Color.Grey)
                .Expand();
        }

        /// <summary>
        /// Prompt the user to select from one of the detected devices.
        /// </summary>
        /// <param name="serialNumbers">List of serial numbers to chose from.</param>
        /// <returns>The serial number of the selected device.</returns>
        private static string GetDeviceSelection(List<AliasedDevice> devices)
        {
            // Convert the device details to strings.
            List<string> aliasedDevices = new();
            foreach (var dev in devices)
            {
                aliasedDevices.Add(dev.ToString());
            }

            SelectionPrompt<string> prompt = new SelectionPrompt<string>()
                    .Title("Connect to which device (serial number)?")
                    .PageSize(10)
                    .EnableSearch()
                    .MoreChoicesText("[grey](Move up and down to reveal more devices)[/]")
                    .AddChoices(aliasedDevices);
            prompt.SearchHighlightStyle = new Style(Color.White, Color.Blue);
            string serialNumber = AnsiConsole.Prompt(prompt);

            return serialNumber.Split(':')[0].Trim();
        }

        /// <summary>
        /// Ask the user to select an option from one of the specified choices.
        /// </summary>
        /// <param name="title">The title/prompt to show</param>
        /// <param name="choices">The list of choices.</param>
        /// <returns>The choice selected (1-based).</returns>
        private static int GetChoice(string title, List<string> choices)
        {
            List<string> formattedChoices = new();
            foreach (var choice in choices)
            {
                formattedChoices.Add($"{formattedChoices.Count + 1}: {choice}");
            }

            SelectionPrompt<string> prompt = new SelectionPrompt<string>()
                    .Title(title)
                    .PageSize(10)
                    .EnableSearch()
                    .MoreChoicesText("[grey](Move up and down to reveal more devices)[/]")
                    .AddChoices(formattedChoices);
            prompt.SearchHighlightStyle = new Style(Color.White, Color.Blue);
            string userChoice = AnsiConsole.Prompt(prompt);

            return int.Parse(userChoice.Split(':')[0].Trim());
        }

        /// <summary>
        /// Get the main grid that presents the power supply data to the user.
        /// </summary>
        /// <param name="supply">The supply instance.</param>
        /// <param name="setpoint">The current setpoint.</param>
        /// <param name="system">The current system parameters.</param>
        /// <param name="active">The active values received by the power supply.</param>
        /// <returns>The grid containing the current state of the device.</returns>
        private static Grid GetDataGrid(PowerSupply supply, PowerSupplySetpoint setpoint, PowerSupplySystemParams system, PowerSupplyActiveState active)
        {
            string controlsCaption = wavegenMode ? "Press Q to Quit." : "Press Q to Quit. Press ? to Show Controls.";
            Grid grid = new Grid()
                .AddColumns(1)
                .AddRow(GetDataTable(supply, setpoint, system, active))
                .AddRow(Align.Center(GetPresetGrid(supply.Output.Preset)))
                .AddRow(new Rule().RuleStyle(scheme.TableAccent))
                .AddRow(GetBarChartGrid(supply, active))
                .AddEmptyRow();

            if (ShowTuiHelpFooter)
            {
                grid.AddRow(new Markup(controlsCaption, scheme.Caption).Centered());
            }

            return grid;
        }

        /// <summary>
        /// Process keyboard events for extended, more complex key strokes.
        /// </summary>
        /// <param name="key">The keypress information.</param>
        /// <returns>The detected keyboard event.</returns>
        private static KeyboardEvent GetKeyboardEventExtended(ConsoleKeyInfo key)
        {
            if (key.Modifiers.HasFlag(ConsoleModifiers.Control | ConsoleModifiers.Shift))
            {
                switch (key.Key)
                {
                    case ConsoleKey.L:
                        ControlsLocked ^= true;
                        if (ControlsLocked)
                        {
                            return KeyboardEvent.LockControls;
                        }
                        else
                        {
                            return KeyboardEvent.UnlockControls;
                        }

                    default:
                        return KeyboardEvent.None;
                }
            }
            else if (key.Modifiers.HasFlag(ConsoleModifiers.Alt))
            {
                switch (key.Key)
                {
                    case ConsoleKey.D0:
                    case ConsoleKey.D1:
                    case ConsoleKey.D2:
                    case ConsoleKey.D3:
                    case ConsoleKey.D4:
                    case ConsoleKey.D5:
                    case ConsoleKey.D6:
                    case ConsoleKey.D7:
                    case ConsoleKey.D8:
                    case ConsoleKey.D9:
                        byte preset = (byte)(key.KeyChar - '0');
                        return KeyboardEvent.SavePreset0 + preset;

                    default:
                        return KeyboardEvent.None;
                }
            }
            else if (key.Modifiers.HasFlag(ConsoleModifiers.Control))
            {
                switch (key.Key)
                {
                    case ConsoleKey.D0:
                    case ConsoleKey.D1:
                    case ConsoleKey.D2:
                    case ConsoleKey.D3:
                    case ConsoleKey.D4:
                    case ConsoleKey.D5:
                    case ConsoleKey.D6:
                    case ConsoleKey.D7:
                    case ConsoleKey.D8:
                    case ConsoleKey.D9:
                        byte preset = (byte)(key.Key - '0');
                        return KeyboardEvent.SavePreset0 + preset;

                    default:
                        return KeyboardEvent.None;
                }
            }
            else if (key.Modifiers.HasFlag(ConsoleModifiers.Shift))
            {
                switch (key.Key)
                {
                    case ConsoleKey.D0:
                    case ConsoleKey.D1:
                    case ConsoleKey.D2:
                    case ConsoleKey.D3:
                    case ConsoleKey.D4:
                    case ConsoleKey.D5:
                    case ConsoleKey.D6:
                    case ConsoleKey.D7:
                    case ConsoleKey.D8:
                    case ConsoleKey.D9:
                        byte preset = (byte)(key.KeyChar - '0');
                        return KeyboardEvent.RecallPreset0 + preset;

                    case ConsoleKey.UpArrow:
                        return KeyboardEvent.IncrementDigit;
                    case ConsoleKey.DownArrow:
                        return KeyboardEvent.DecrementDigit;

                    default:
                        return KeyboardEvent.None;
                }
            }
            else
            {
                switch (key.Key)
                {
                    case ConsoleKey.UpArrow:
                        return KeyboardEvent.PreviousControl;
                    case ConsoleKey.DownArrow:
                        return KeyboardEvent.NextControl;
                    case ConsoleKey.RightArrow:
                        return KeyboardEvent.PreviousDigit;
                    case ConsoleKey.LeftArrow:
                        return KeyboardEvent.NextDigit;
                    case ConsoleKey.Enter:
                    default:
                        return KeyboardEvent.None;
                }
            }
        }

        /// <summary>
        /// Processes key press events. To be called regularly by the application task.
        /// </summary>
        /// <returns>The detected keyboard event.</returns>
        private static KeyboardEvent GetKeyboardEvent()
        {
            if (!Console.KeyAvailable)
            {
                return KeyboardEvent.None;
            }

            ConsoleKeyInfo key = Console.ReadKey(true);

            // Flush the input buffer.
            while (Console.KeyAvailable)
                Console.ReadKey(false);

            if (ViewMode == ViewMode.Controls)
            {
                return KeyboardEvent.ReturnToNormal;
            }
            else if (ViewMode == ViewMode.DeviceInfo)
            {
                return KeyboardEvent.ReturnToNormal;
            }
            else if (ViewMode == ViewMode.Protections)
            {
                return KeyboardEvent.ReturnToNormal;
            }
            else if (ControlsLocked == true)
            {
                switch (key.KeyChar)
                {
                    case '\f':
                        // This is related to "Ctrl + Shift + L"
                        return GetKeyboardEventExtended(key);
                    case '?':
                    case '/':
                        return KeyboardEvent.ShowControls;
                    case 'i':
                    case 'I':
                        return KeyboardEvent.ShowDeviceInfo;
                    default:
                        // Ignore all other operations.
                        break;
                }

                return KeyboardEvent.None;
            }
            else
            {
                switch (key.Key)
                {
                    case ConsoleKey.UpArrow:
                    case ConsoleKey.DownArrow:
                    case ConsoleKey.RightArrow:
                    case ConsoleKey.LeftArrow:
                    case ConsoleKey.Enter:
                    case ConsoleKey.L:
                        // This is related to:
                        // Navigation keys, and other keystrokes involving
                        // Control/Shift/Alt. For instance: "Ctrl + Shift + L"
                        return GetKeyboardEventExtended(key);
                    case ConsoleKey.D0:
                    case ConsoleKey.D1:
                    case ConsoleKey.D2:
                    case ConsoleKey.D3:
                    case ConsoleKey.D4:
                    case ConsoleKey.D5:
                    case ConsoleKey.D6:
                    case ConsoleKey.D7:
                    case ConsoleKey.D8:
                    case ConsoleKey.D9:
                        byte preset = (byte)(key.Key - ConsoleKey.D0);
                        if (key.Modifiers.HasFlag(ConsoleModifiers.Alt))
                        {
                            return KeyboardEvent.SavePreset0 + preset;
                        }
                        else if (key.Modifiers.HasFlag(ConsoleModifiers.Shift))
                        {
                            return KeyboardEvent.SetPreset0 + preset;
                        }
                        else
                        {
                            return KeyboardEvent.RecallPreset0 + preset;
                        }
                    case ConsoleKey.W:
                        if (key.KeyChar == 'w')
                        {
                            return KeyboardEvent.IncrementVoltage;
                        }
                        else
                        {
                            return KeyboardEvent.IncrementVoltage10x;
                        }
                    case ConsoleKey.S:
                        if (key.KeyChar == 's')
                        {
                            return KeyboardEvent.DecrementVoltage;
                        }
                        else
                        {
                            return KeyboardEvent.DecrementVoltage10x;
                        }
                    case ConsoleKey.D:
                        if (key.KeyChar == 'd')
                        {
                            return KeyboardEvent.IncrementCurrent;
                        }
                        else
                        {
                            return KeyboardEvent.IncrementCurrent10x;
                        }
                    case ConsoleKey.A:
                        if (key.KeyChar == 'a')
                        {
                            return KeyboardEvent.DecrementCurrent;
                        }
                        else
                        {
                            return KeyboardEvent.DecrementCurrent10x;
                        }
                    case ConsoleKey.Q:
                        return KeyboardEvent.Quit;
                    case ConsoleKey.I:
                        return KeyboardEvent.ShowDeviceInfo;
                    default:
                        // Process keys that partially fall under OEM designations.
                        switch (key.KeyChar)
                        {
                            case '+':
                            case '=':
                                return KeyboardEvent.OutputOn;
                            case '-':
                            case '_':
                                return KeyboardEvent.OutputOff;
                            case '?':
                            case '/':
                                return KeyboardEvent.ShowControls;
                            case '`':
                            case '~':
                                return KeyboardEvent.OutputToggle;
                            default:
                                return KeyboardEvent.None;
                        }
                }
            }
        }
    }
}
