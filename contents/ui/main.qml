import QtQuick
import QtQuick.Layouts
import org.kde.plasma.plasmoid
import org.kde.plasma.components as PlasmaComponents
import org.kde.kirigami as Kirigami
import org.kde.plasma.core as PlasmaCore
import org.kde.plasma.plasma5support as P5Support

PlasmoidItem {
    id: root

    readonly property var sensors: JSON.parse(Plasmoid.configuration.sensors)
    readonly property bool horizontal: Plasmoid.formFactor !== 3 // 3 = Vertical
    // formFactor 2 = Horizontal panel, 3 = Vertical panel
    readonly property bool inPanel: Plasmoid.formFactor === 2 || Plasmoid.formFactor === 3

    preferredRepresentation: fullRepresentation
    Plasmoid.backgroundHints: PlasmaCore.Types.DefaultBackground | PlasmaCore.Types.ConfigurableBackground
    toolTipMainText: "Thermal Peek"
    toolTipSubText: sensors.length ? sensors.map(s => (s.tag ? s.tag + " – " : "") + s.name).join("\n") : i18n("No sensors selected. Right-click → Configure…")

    // Right-click → Quit (red): removes the widget from the panel or desktop. A Plasma widget has no
    // process of its own (it lives inside plasmashell), so removing it is what stops it. Plasma shows
    // its usual "widget removed" notification with Undo.
    Plasmoid.contextualActions: [
        PlasmaCore.Action {
            text: Qt.locale().name.startsWith("sk") ? "Ukončiť" : i18n("Quit")
            // a menu item's text cannot be coloured, so the icon carries the red
            icon.name: decodeURIComponent(Qt.resolvedUrl("../icons/quit.svg").toString().replace(/^file:\/\//, ""))
            onTriggered: Plasmoid.internalAction("remove").trigger()
        }
    ]

    // Panel thickness comes from the panel itself (root), never from our own content: no size loop.
    readonly property real thickness: horizontal ? root.height : root.width

    // ---- opt-in journal logging of dangerous temperatures (see TempLogger.qml) ----
    property int logSeq: 0
    P5Support.DataSource {
        id: shell
        engine: "executable"
        onNewData: (source) => disconnectSource(source)
    }
    function logToJournal(priority, message) {
        const q = s => "'" + String(s).replace(/'/g, "'\\''") + "'";
        // the trailing comment keeps each command string unique so the engine runs it again
        shell.connectSource("logger -t thermalpeek -p " + priority + " -- " + q(message) + " #" + (++logSeq));
    }
    Repeater {
        model: Plasmoid.configuration.logEnabled ? root.sensors : []
        TempLogger {
            required property var modelData
            sensorId: modelData.sensorId
            sensorName: modelData.name
            cfg: Plasmoid.configuration
            run: root.logToJournal
        }
    }

    fullRepresentation: Item {
        id: full
        // In a panel only the panel's long axis follows the content; the other axis is the panel's.
        // On the desktop the widget is freely resizable (graph / grid fill the whole card).
        Layout.minimumWidth:  !root.inPanel ? Kirigami.Units.gridUnit * 8 : (!root.horizontal ? 0 : (root.sensors.length ? grid.implicitWidth : Kirigami.Units.iconSizes.medium))
        Layout.minimumHeight: !root.inPanel ? Kirigami.Units.gridUnit * 6 : (root.horizontal ? 0 : (root.sensors.length ? grid.implicitHeight : Kirigami.Units.iconSizes.medium))
        Layout.preferredWidth:  !root.inPanel ? Kirigami.Units.gridUnit * 18 : Layout.minimumWidth
        Layout.preferredHeight: !root.inPanel ? Kirigami.Units.gridUnit * 14 : Layout.minimumHeight

        GridLayout {
            id: grid
            anchors.centerIn: parent
            visible: root.inPanel && root.sensors.length > 0
            rows: root.horizontal ? 1 : -1
            columns: root.horizontal ? -1 : 1
            columnSpacing: Plasmoid.configuration.itemSpacing
            rowSpacing: Plasmoid.configuration.itemSpacing

            Repeater {
                model: root.sensors
                SensorItem {
                    required property var modelData
                    sensorId: modelData.sensorId
                    sensorName: modelData.name
                    sensorTag: modelData.tag ?? ""
                    sensorIcon: modelData.icon ?? "auto"
                    cfg: Plasmoid.configuration
                    inPanel: root.inPanel
                    panelThickness: root.thickness
                }
            }
        }

        // Empty state: just an icon in a panel (hover for the hint), text on the desktop
        Kirigami.Icon {
            anchors.centerIn: parent
            visible: root.sensors.length === 0 && root.inPanel
            source: "temperature-warm"
            width: Math.min(parent.width, parent.height); height: width
        }
        DesktopView {
            anchors.fill: parent
            visible: !root.inPanel
            sensors: root.sensors
        }
    }
}
