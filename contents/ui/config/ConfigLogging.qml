import QtQuick
import QtQuick.Controls as QQC2
import QtQuick.Layouts
import org.kde.kirigami as Kirigami
import org.kde.kcmutils as KCM

// Opt-in logging of dangerous temperatures to the system journal
KCM.SimpleKCM {
    id: page
    property bool cfg_logEnabled
    property int  cfg_logThreshold
    property int  cfg_logInterval

    Kirigami.FormLayout {
        Kirigami.InlineMessage {
            Kirigami.FormData.isSection: true
            Layout.fillWidth: true
            visible: true
            text: i18n("When enabled, every selected sensor at or above the limit is written to the system journal: immediately on the first occurrence, then repeatedly at the chosen interval, and once when it cools down. Read it with: journalctl -t thermalpeek")
        }
        QQC2.CheckBox { text: i18n("Log dangerous temperatures to the system journal"); checked: page.cfg_logEnabled
                        onToggled: page.cfg_logEnabled = checked }
        QQC2.SpinBox { Kirigami.FormData.label: i18n("Log at or above (°C):"); from: 30; to: 150; value: page.cfg_logThreshold
                       enabled: page.cfg_logEnabled; onValueModified: page.cfg_logThreshold = value }
        QQC2.SpinBox { Kirigami.FormData.label: i18n("Repeat while hot, every (s):"); from: 5; to: 3600; stepSize: 5; value: page.cfg_logInterval
                       enabled: page.cfg_logEnabled; onValueModified: page.cfg_logInterval = value }
        QQC2.Label {
            Layout.maximumWidth: Kirigami.Units.gridUnit * 20
            wrapMode: Text.WordWrap
            font: Kirigami.Theme.smallFont
            text: i18n("The limit is always in °C. Entries use tag thermalpeek (warning when hot, notice when back to normal). Needs the logger tool (util-linux). Logging only runs while the widget is loaded.")
        }
    }
}
