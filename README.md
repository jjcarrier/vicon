# VICON: Power Controller

[![CI](https://github.com/jjcarrier/vicon/actions/workflows/ci.yml/badge.svg)](https://github.com/jjcarrier/vicon/actions/workflows/ci.yml)

## Description

`vicon` : (vī'con) Short for V-I-Console and a play on the pronunciation of viking.

A cross-platform CLI/TUI for controlling the AlienTek DP100 (ATK-DP100) over USB.

<!-- markdownlint-disable -->
<p align="center">
  <img
    width="300"
    src="images/drawing.svg"
    alt="vicon – A power controller console"
  />
</p>
<!-- markdownlint-enable -->

> [!WARNING]
> First time users, please exercise caution. Experiment while the device
> under test is under direct supervision to prevent possible harm.
>
> There is no guarantee that the functionality currently provided will remain
> compatible/available in future revisions. A best effort notification system
> is in place to help make users aware of possible breaking changes. Use extra
> caution during these events.
>
> Feedback/suggestions/bug reports are very much welcome and should be issued via
> a GitHub issue. It is highly recommended to review the issues page prior to
> use to understand any known issues with the tool so you may assess the risk of
> using this while in this early release state.

## Checklist / Features

Below is a basic overview of `vicon` functionality:

- [x] Built on .NET 10 for cross-platform support.
- [x] CLI supported
  - Serial processing of commands, allowing for complex control sequences.
  - Normal-style and JSON-style output to provide option for human readability
    and tool integration.
- [x] Text-UI (TUI) supported
  - A streamlined text-based user interface providing control with minimal and
    intuitive keystrokes.
- [x] Waveform Generator (AWG)
  - A basic JSON file format is used to describe setpoint sequences for
    generating arbitrary waveforms (low speed).
- [x] Wireshark USB dissector
- [x] PowerShell tab-completions
- [x] JSON output
  - Providing a convenient way to integrate with other tooling.
- [x] Serial command line processing
  - For most options/commands, the order in which they are specified in the
    command argument list determine the execution order. This aids in simple
    scripting for automated workloads.
- [x] Multi-device supported
  - Mechanisms such as `--enumerate` and `--serial` improve user experience when
    working with multiple DP100s.
- [x] Supports a TUI lock function to prevent accidental button presses
- [x] Supports basic TUI theme option for user to select from one of the pre-defined
  color themes.
- [x] Supports a SCPI-like socket server interface for additional automation options.

<!-- markdownlint-disable -->
<p align="center">
  <img
    width="500"
    src="images/dp100.png"
    alt="Alientek-DP100"
  />
</p>
<!-- markdownlint-enable -->

## Software Requirements

### Common

The TUI uses special characters which may not be available in all font types.
It is strongly recommended to use a Monospaced Nerd Font.
[FiraCode Nerd Font Mono](https://github.com/Trzcin/Fira-Code-Nerd) is recommended
however other fonts should work using similar styling.

### Windows

- .NET 10 SDK
  - `winget install Microsoft.DotNet.SDK.10`
    - NOTE: A system reboot is recommended after install.
- (Optional) Visual Studio 2022 / MSBuild / NuGet
  - Visual Studio `.NET desktop environment` workload.
  - Dedicated nuget install: `winget install Microsoft.NuGet`.

### macOS

- .NET 10 SDK
- NOTE: vicon uses a cooperative lock in the temporary directory to prevent vicon
  processes sharing that directory from controlling the same DP100. Other HID
  programs do not necessarily honor this lock.

### Linux

- .NET 10 SDK
  - `sudo apt install dotnet-sdk-10.0`
- For user-level access install the provided udev-rule.

```sh
sudo cp ./udev/99-atk-dp100.rules /etc/udev/rules.d/99-atk-dp100.rules
```

Then either reboot the device or reload the rules rules (the device may need to
be reconnected):

```sh
sudo udevadm control --reload
sudo systemctl daemon-reload
```

> [!NOTE]
> This should work both for a Linux PC and Raspberry Pi (running bookworm).
> If the application is consuming too many resources, consider setting the
> polling interval in `--interactive` to a higher setting. This should
> reduce the burden on the CPU but at the cost of responsiveness.

## Initial Setup

Checkout and configure the repository via:

```pwsh
git clone --recurse-submodules https://github.com/jjcarrier/vicon.git
cd vicon
```

> [!NOTE]
> If the `--recurse-submodules` option was skipped in the clone step, please run
> the following prior to continuing:
> `git submodule update --init --recursive`

Build the project via:

```pwsh
dotnet build
```

Add the build directory to your PowerShell `$PROFILE`, Bash's `bash.rc`, or other
shell run configuration file of your choosing to make the command available from
any directory.

Run the follow command for help documentation:

```pwsh
vicon --help
```

## CLI Examples

<details>
  <summary>Read Output Configs</summary>

This example shows how to read out the various configurable parameters of the device.

```pwsh
vicon --read-sys --read-out --read-pre 0 10 --json
```

```output
{"Command":"ReadSystem","Response":{"SystemParams":{"OPP":30,"OTP":60,"RPP":true,"AutoOn":false,"Backlight":1,"Volume":2}}}
{"Command":"ReadOutput","Response":{"Output":{"On":false,"Preset":0,"Setpoint":{"Voltage":3300,"Current":300,"OVP":8125,"OCP":250}}}}
{"Command":"ReadPreset","Response":{"Index":0,"Preset":{"Voltage":3300,"Current":300,"OVP":8125,"OCP":250}}}
{"Command":"ReadPreset","Response":{"Index":1,"Preset":{"Voltage":3300,"Current":200,"OVP":3500,"OCP":500}}}
...
{"Command":"ReadPreset","Response":{"Index":9,"Preset":{"Voltage":10000,"Current":5000,"OVP":30500,"OCP":5050}}}
```

</details>

<details>
  <summary>Basic Control</summary>

This example sets the output to 3.3V and a max current of 500mA. Afterwards,
delay for 500ms and then turn the output on, delay for 5 seconds and finally
turn the output off. All commands and responses are output in JSON format.

```pwsh
vicon --mv 3300 --ma 500 --delay 500 --on --delay 5000 --off --json
```

```output
{"Command":"WriteVoltage","Response":{"Voltage":3300,"Current":500,"OVP":8125,"OCP":250}}
{"Command":"WriteCurrent","Response":{"Voltage":3300,"Current":500,"OVP":8125,"OCP":250}}
{"Command":"WriteOutputOn","Response":{"On":true}}
{"Command":"WriteOutputOff","Response":{"On":false}}
```

</details>

<details>
  <summary>Monitoring Output</summary>

This example is a more involved example showing how one may read data from the
JSON output and convert it into a tabular form using PowerShell cmdlets. This
primarily serves to illustrate how PowerShell may be used as glue logic between
two CLI utilities to perform a more complicated task.

```pwsh
vicon --off --delay 1000 --mv 7500 --ma 400 --on --ra 50 1 --json | `
  ForEach-Object { $_ | ConvertFrom-Json } | `
  Where-Object { $_.Command -eq 'ReadActState' } | `
  Select-Object -ExpandProperty Response | `
  Select-Object -ExpandProperty ActiveState | `
  Select-Object -Property Timestamp,FaultStatus,OutputMode,Voltage,Current | `
  Format-Table
```

```output
Timestamp        FaultStatus OutputMode Voltage Current
---------        ----------- ---------- ------- -------
11:50:50.6286131           0          0     285      61
11:50:50.6421596           0          1    6432     188
11:50:50.6574657           0          1    7087     148
11:50:50.6719755           0          1    7296     108
11:50:50.6871800           0          1    7399      79
11:50:50.7029259           0          1    7450      56
11:50:50.7182109           0          1    7472      41
11:50:50.7325633           0          1    7482      30
11:50:50.7484842           0          1    7486      23
11:50:50.7635261           0          1    7488      18
11:50:50.7795500           0          1    7490      14
11:50:50.7959834           0          1    7491      17
11:50:50.8123372           0          1    7492      19
...
```

</details>

## Interactive Mode (TUI)

A fully featured text user interface (TUI) is available via the `--interactive`
option.

```pwsh
vicon --interactive
```

<!-- markdownlint-disable -->
<p align="center">
  <img
    src="images/interactive-mode.gif"
    alt="interactive mode"
  />
</p>
<!-- markdownlint-enable -->

> [!IMPORTANT]
> The `Ctrl + C` keystroke will immediately exit interactive-mode but will allow
> for post-interactive commands to execute. This way, a safe series of operations
> may be performed at conclusion of this mode regardless of whether the user
> exits with `q` keystroke or `Ctrl + C`.

### SCPI Server Mode

The application can host a socket-based SCPI-like control endpoint with
`--server` and an `IP:PORT` endpoint:

```pwsh
vicon --server 127.0.0.1:5025
```

If `--interactive` is also set, the TUI continues to run while the server
accepts remote control commands:

```pwsh
vicon --interactive --server 127.0.0.1:5025
```

Notes:

- `--server` can run headless or alongside `--interactive`.
- Commands are newline-delimited and ASCII.
- Multiple commands can be sent in a single line using `;` separators.
- `QUIT` closes the current client connection.
- `EXIT` closes the current client and stops the server.

### SCPI Client Mode

The application can also execute supported CLI operations against a remote
SCPI-like server:

```pwsh
vicon --client 127.0.0.1:5025 --read-out
vicon --client 127.0.0.1:5025 --mv 5000 --ma 1000 --on
```

Notes:

- `--interactive` is currently not supported with `--client`.
- `--load`, `--save`, `--check`, `--enumerate`, and `--serial` remain local-device features and are not supported with `--client`.

Supported SCPI-like commands:

Long-form keywords are also accepted case-insensitively for the command groups below. For example, `SYSTEM:DEVICE?`, `SOURCE:VOLTAGE?`, and `MEASURE:ALL?` are valid alongside their abbreviated forms. This only applies to keyword contractions such as `SYST`/`SYSTEM`; device-specific terms such as `RPP` remain unchanged.

| Command | Description |
|---------|-------------|
| `*IDN?` | Returns an identification string in the form `AlienTek,<type>,<serial>,<software-version>`. |
| `SYST:DEV?` | Returns detailed device metadata: type, serial number, manufacturing date, hardware version, software version, bootloader version, and software state. Long form accepted: `SYSTEM:DEVICE?`. |
| `OUTP?` | Returns the current output state as `1` for on or `0` for off. Long form accepted: `OUTPUT?`. |
| `OUTP <0\|1\|OFF\|ON>` | Sets the output state. Accepts `0`/`OFF` to disable output and `1`/`ON` to enable it. Long form accepted: `OUTPUT <...>`. |
| `PRES?` | Returns the currently selected preset index `0-9`. Long form accepted: `PRESET?`. |
| `PRES:READ? <0-9>` | Reads the specified preset and returns `voltage,current,ovp,ocp`. Long form accepted: `PRESET:READ? <0-9>`. |
| `SOUR:VOLT?` | Returns the configured output voltage setpoint in millivolts. Long form accepted: `SOURCE:VOLTAGE?`. |
| `SOUR:VOLT <mV>` | Sets the output voltage setpoint in millivolts. Long form accepted: `SOURCE:VOLTAGE <mV>`. |
| `SOUR:CURR?` | Returns the configured output current setpoint in milliamps. Long form accepted: `SOURCE:CURRENT?`. |
| `SOUR:CURR <mA>` | Sets the output current setpoint in milliamps. Long form accepted: `SOURCE:CURRENT <mA>`. |
| `SOUR:VOLT:PROT?` | Returns the preset over-voltage protection level in millivolts. Long form accepted: `SOURCE:VOLTAGE:PROTECTION?`. |
| `SOUR:VOLT:PROT <mV>` | Sets the preset over-voltage protection level in millivolts for the active preset. Long form accepted: `SOURCE:VOLTAGE:PROTECTION <mV>`. |
| `SOUR:CURR:PROT?` | Returns the preset over-current protection level in milliamps. Long form accepted: `SOURCE:CURRENT:PROTECTION?`. |
| `SOUR:CURR:PROT <mA>` | Sets the preset over-current protection level in milliamps for the active preset. Long form accepted: `SOURCE:CURRENT:PROTECTION <mA>`. |
| `SYST:PROT:POW?` | Returns the system over-power protection threshold in units of `0.1 W`. Long form accepted: `SYSTEM:PROTECTION:POWER?`. |
| `SYST:PROT:POW <0.1W>` | Sets the system over-power protection threshold in units of `0.1 W`. Long form accepted: `SYSTEM:PROTECTION:POWER <0.1W>`. |
| `SYST:PROT:TEMP?` | Returns the system over-temperature protection threshold in degrees Celsius. Long form accepted: `SYSTEM:PROTECTION:TEMPERATURE?`. |
| `SYST:PROT:TEMP <C>` | Sets the system over-temperature protection threshold in degrees Celsius. Long form accepted: `SYSTEM:PROTECTION:TEMPERATURE <C>`. |
| `SYST:RPP?` | Returns reverse polarity protection state as `1` or `0`. `RPP` is not expanded to a long form. |
| `SYST:RPP <0\|1>` | Enables or disables reverse polarity protection. `RPP` is not expanded to a long form. |
| `SYST:AUTO?` | Returns whether automatic output-on at device startup is enabled as `1` or `0`. Long form accepted: `SYSTEM:AUTO?`. |
| `SYST:AUTO <0\|1>` | Enables or disables automatic output-on at device startup. Long form accepted: `SYSTEM:AUTO <0\|1>`. |
| `SYST:VOL?` | Returns the configured volume level `0-4`. Long form accepted: `SYSTEM:VOLUME?`. |
| `SYST:VOL <0-4>` | Sets the configured volume level `0-4`. Long form accepted: `SYSTEM:VOLUME <0-4>`. |
| `SYST:BACK?` | Returns the configured backlight level `0-4`. Long form accepted: `SYSTEM:BACKLIGHT?`. |
| `SYST:BACK <0-4>` | Sets the configured backlight level `0-4`. Long form accepted: `SYSTEM:BACKLIGHT <0-4>`. |
| `MEAS:VOLT?` | Returns the measured output voltage in millivolts. Long form accepted: `MEASURE:VOLTAGE?`. |
| `MEAS:CURR?` | Returns the measured output current in milliamps. Long form accepted: `MEASURE:CURRENT?`. |
| `MEAS:POW?` | Returns the measured output power in milliwatts with one decimal place. Long form accepted: `MEASURE:POWER?`. |
| `MEAS:ALL?` | Returns a comma-separated measurement snapshot: input voltage, output voltage, output current, output power, max output voltage, temperature 1, temperature 2, USB 5V voltage, output mode, and fault status. Long form accepted: `MEASURE:ALL?`. |
| `PRES:USE <0-9>` | Loads the specified preset from non-volatile storage. Long form accepted: `PRESET:USE <0-9>`. |
| `PRES:RECALL <0-9>` | Loads the specified preset from volatile state. Long form accepted: `PRESET:RECALL <0-9>`. |
| `SYST:HELP?` | Returns the supported SCPI-like command list. Long form accepted: `SYSTEM:HELP?`. |
| `SYST:ERR?` | Returns the current server error status. The current implementation reports `0,No error`. Long form accepted: `SYSTEM:ERROR?`. |

### TUI Overview

#### Columns

The Text-Based User Interface (TUI) consists of three primary columns of
information.

| Column   | Description                                                       |
|----------|-------------------------------------------------------------------|
| Setpoint | Responsible for setting the desired voltage and current levels on the output. |
| Limit    | Responsible for setting the desired limits for voltage (OVP), current (OCP), power (OPP), and temperature (OTP). OVP and OCP are applied at a per-preset level and are not automatically applied (i.e. the user must issue `Alt + 0-9` to store/apply the value). When these values are modified, the data entry will blink to indicate that the modified value has not been applied to the device. For OPP and OTP, these are applied at the system-level and are applied immediately. If for whatever reason these are not applied, the value will also blink. |
| Actual   | Reports the actual values sensed/reported by the device. |

#### Presets

Below the tabular data of the TUI is a row of numbers from `0`-`9`. These
represent the presets. The one that is highlighted represents the currently
loaded preset, though the `voltage` and `current` values stored in this preset
may differ from the values currently set on the output. To load/recall a preset
simply involves pressing the corresponding number. If the output is currently `ON`
the output will switch to `OFF`.

To restore a preset from non-volatile storage, press `p` followed by its number
(`0`-`9`). Pressing another key cancels the pending restore. As with other
controls, queued input may be discarded after a slow operation.

> [!NOTE]
> It is possible during transition from one preset to another that `OVP`/`OCP`
> faults trigger. In favor of keeping the UI responsive only moderate delay
> logic has been applied to mitigate the majority of these events, but the
> time required for completely mitigating the issue is in the realm of seconds.

#### Bar Graphs

At the bottom of the interface are two bar graphs that represent the voltage
and current output levels in respect to their corresponding limits (`OVP`/`OCP`).

If `V[max]` is below `OVP` then this is considered the referenced voltage
limit.

This graph uses special characters to provide high-resolution display
allowing the user to visually detect fluctuations in the outputs and how much
margin there is between the corresponding limits.

#### Fault State

When a fault occurs the corresponding fault status will be prominently displayed
in the top left of the interface. Depending on the applied-theme, the UI color
scheme may switch to further differentiate this state from the normal state.

#### Locked State

The TUI supports a locked state toggled via `Ctrl + L` (also `Ctrl + Shift + L`
where the terminal reports it). This prevents accidental modification of the
output while `LOCKED` is displayed in the top right of the interface. `q` does
not exit while locked; `Ctrl + C` remains available as an emergency exit.
Depending on the applied-theme, the UI color scheme may switch to further
differentiate this state from the normal state.

#### AWG Mode

Similar to the `LOCKED` state, the `AWG` will be presented in the top right of
the interface. While in the mode most interactive functionality is disabled.
The arbitrary waveform generation logic is solely driven by the loaded json
configuration.

#### Non-Volatile Parameters

When non-volatile parameters are modified, the corresponding elements in the TUI
will start to blink and remain in this state until the values have actually been
written to non-volatile memory. This is done automatically with system
parameters, but for `presets` the user must manually save the presets via the
corresponding `Alt + 0-9` key stroke.

#### Themes

Currently themes are provided via predefined configurations. A future update may
introduce customizable themes.

The below are the basic themes available. More may be defined in future updates,
see `--help` for more details on the `--theme` option.

- `classic`
  The (mostly) original theme used in this application. Offers mixed coloring to
  help convey operating status.
- `black-and-white`
  A (mostly) black-and-white option that is perhaps the best option for terminal
  compatibility.
- `grey`
  A monotone color palette, for those that like to keep things simple.
- Various color-accented themes:
  - `dark-red`, `dark-green`, `blue`, `blue-violet`, `dark-magenta`, `cyan`, `gold`

<!-- markdownlint-disable -->
<p align="center">
  <img src="images/theme-black-and-white.png" alt="black-and-white-theme" style="width:300px;"/><img src="images/theme-grey.png" alt="grey-theme" style="width:300px;"/>
  <img src="images/theme-dark-red.png" alt="dark-red-theme" style="width:300px;"/><img src="images/theme-dark-green.png" alt="dark-green-theme" style="width:300px;"/>
  <img src="images/theme-blue.png" alt="blue-theme" style="width:300px;"/><img src="images/theme-blue-violet.png" alt="blue-violet-theme" style="width:300px;"/>
  <img src="images/theme-dark-magenta.png" alt="dark-magenta-theme" style="width:300px;"/><img src="images/theme-cyan.png" alt="cyan-theme" style="width:300px;"/>
  <img src="images/theme-gold.png" alt="gold-theme" style="width:300px;"/>
</p>
<!-- markdownlint-enable -->

## Additional

### Tab-Completions

A tab-completer is available in the `completion` folder, offering an improved
user-experience. This module leverages [PS-HelpParser](https://github.com/jjcarrier/PS-HelpParser)
to automatically parse the help documentation and provide tab-completion results
to the user.

The completion file is provided in:

```pwsh
./completion/VIConCompletion.psm1
```

With the `HelpParser` module installed via
[PSGallery](https://www.powershellgallery.com/packages/HelpParser) import both
the parser and the completion module via:

```pwsh
Import-Module HelpParser
Import-Module <full_path_to_file>/VIConCompletion.psm1
```

Add the above to your `$PROFILE` to make the changes persist between sessions.

A bash completion script is also available in:

```bash
./completion/VIConCompletion.sh
```

Source it in your shell profile (for example `~/.bashrc`):

```bash
source /path/to/VIConCompletion.sh
```

Published releases contain an `install.sh` which will install this system-wide
however it may require additional configuration in the shell environment. For
instance for `zsh` it may be necessary to add the following to `~/.zshrc`:

```zsh
autoload bashcompinit && bashcompinit
for completion_file in /etc/bash_completion.d/*; do
    source "$completion_file"
done
```

### WireShark Dissector

A Lua dissector is provided in the `./wireshark/` directory.
This dissector offers a way to debug and investigate behavior of the ATK-DP100's
HID interface.

## License

Copyright © Jon Carrier

This project is licensed under the MIT license. For more details please refer to
[LICENSE](./LICENSE). This software depends on the following third party
components:

- Spectre.Console (https://github.com/spectreconsole/spectre.console/blob/main/LICENSE.md)
- HidSharp (https://github.com/IntergatedCircuits/HidSharp/blob/master/License.txt)
