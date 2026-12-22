import { useState } from "react"
import { useTranslation } from "react-i18next"
import { Button } from "@/components/ui/button"
import { Card, CardContent } from "@/components/ui/card"
import { Input as PlainInput } from "@/components/ui/input"
import { Switch } from "@/components/ui/switch"
import Input from "@/components/Input"
import messageExchange from "@/lib/messageExchange"
import Settings from "@/types/settings"
import SettingsRow from "./SettingsRow"

interface SimulatorSettingsCardProps {
  values: Partial<Settings>
  onChange: <K extends keyof Settings>(key: K, value: Settings[K]) => void
}

export default function SimulatorSettingsCard({
  values,
  onChange,
}: SimulatorSettingsCardProps) {
  const { t } = useTranslation("settings")

  const proSimHost = values.ProSimHost ?? "localhost"
  const proSimPort = values.ProSimPort ?? 8080
  const proSimAutoConnect = values.ProSimAutoConnectEnabled ?? false
  const proSimMaxRetry = values.ProSimMaxRetryAttempts ?? 5

  const starCitizenHost = values.StarCitizenHost ?? "127.0.0.1"
  const starCitizenPort = values.StarCitizenPort ?? 2942
  const starCitizenAutoConnect = values.StarCitizenAutoConnectEnabled ?? true

  // The passphrase is not part of the settings: those can be synced to the cloud,
  // the passphrase has to stay on this computer. It is sent on its own and the
  // backend never sends it back, so the field starts empty every time.
  const [starCitizenPassphrase, setStarCitizenPassphrase] = useState("")
  const [starCitizenPassphraseSaved, setStarCitizenPassphraseSaved] =
    useState(false)

  const saveStarCitizenPassphrase = () => {
    messageExchange.publish({
      key: "CommandStarCitizenPassphrase",
      payload: { Passphrase: starCitizenPassphrase.trim() },
    })
    setStarCitizenPassphrase("")
    setStarCitizenPassphraseSaved(true)
  }

  return (
    <Card className="w-full">
      <CardContent className="flex flex-col gap-6 p-6">
        <div className="flex flex-col gap-3">
          <h3 className="text-base font-bold">
            {t("Settings.Simulator.ProSim.Title")}
          </h3>

          <div className="flex flex-col gap-1">
            {/* Auto Connect */}
            <SettingsRow
              label={t("Settings.Simulator.ProSim.AutoConnect")}
              htmlFor="prosim-auto-connect"
            >
              <Switch
                id="prosim-auto-connect"
                checked={proSimAutoConnect}
                onCheckedChange={(checked) =>
                  onChange("ProSimAutoConnectEnabled", !!checked)
                }
              />
            </SettingsRow>

            {/* Connection Settings: Host & Port */}
            <SettingsRow
              label={t("Settings.Simulator.ProSim.ConnectionSettings")}
              htmlFor="prosim-host"
            >
              <div className="flex items-center gap-2">
                <Input
                  id="prosim-host"
                  type="text"
                  value={proSimHost}
                  onChange={(value) => onChange("ProSimHost", String(value))}
                  placeholder={t("Settings.Simulator.ProSim.Host", "Host")}
                  className="w-32"
                />
                <span className="text-muted-foreground text-sm">:</span>
                <Input
                  id="prosim-port"
                  type="number"
                  value={proSimPort}
                  onChange={(value) =>
                    onChange("ProSimPort", parseInt(String(value)) || 0)
                  }
                  placeholder={t("Settings.Simulator.ProSim.Port", "Port")}
                  className="w-20"
                />
              </div>
            </SettingsRow>

            {/* Max Retry Attempts */}
            <SettingsRow
              label={t("Settings.Simulator.ProSim.MaxRetryAttempts")}
              htmlFor="prosim-max-retry"
            >
              <Input
                id="prosim-max-retry"
                type="number"
                min={1}
                max={20}
                className="w-20"
                value={proSimMaxRetry}
                onChange={(value) =>
                  onChange(
                    "ProSimMaxRetryAttempts",
                    parseInt(String(value)) || 1,
                  )
                }
              />
            </SettingsRow>
          </div>
        </div>

        <div className="flex flex-col gap-3">
          <h3 className="text-base font-bold">
            {t("Settings.Simulator.StarCitizen.Title")}
          </h3>

          <div className="flex flex-col gap-1">
            {/* Auto Connect */}
            <SettingsRow
              label={t("Settings.Simulator.StarCitizen.AutoConnect")}
              htmlFor="starcitizen-auto-connect"
            >
              <Switch
                id="starcitizen-auto-connect"
                checked={starCitizenAutoConnect}
                onCheckedChange={(checked) =>
                  onChange("StarCitizenAutoConnectEnabled", !!checked)
                }
              />
            </SettingsRow>

            {/* Connection Settings: Host & Port */}
            <SettingsRow
              label={t("Settings.Simulator.StarCitizen.ConnectionSettings")}
              htmlFor="starcitizen-host"
            >
              <div className="flex items-center gap-2">
                <Input
                  id="starcitizen-host"
                  type="text"
                  value={starCitizenHost}
                  onChange={(value) =>
                    onChange("StarCitizenHost", String(value))
                  }
                  placeholder={t("Settings.Simulator.StarCitizen.Host")}
                  className="w-32"
                />
                <span className="text-muted-foreground text-sm">:</span>
                <Input
                  id="starcitizen-port"
                  type="number"
                  value={starCitizenPort}
                  onChange={(value) =>
                    onChange("StarCitizenPort", parseInt(String(value)) || 0)
                  }
                  placeholder={t("Settings.Simulator.StarCitizen.Port")}
                  className="w-20"
                />
              </div>
            </SettingsRow>

            {/* Passphrase: stored at once and on this computer only */}
            <SettingsRow
              label={t("Settings.Simulator.StarCitizen.Passphrase")}
              description={
                starCitizenPassphraseSaved
                  ? t("Settings.Simulator.StarCitizen.PassphraseSaved")
                  : t("Settings.Simulator.StarCitizen.PassphraseHelp")
              }
              htmlFor="starcitizen-passphrase"
            >
              <div className="flex items-center gap-2">
                <PlainInput
                  id="starcitizen-passphrase"
                  type="password"
                  autoComplete="off"
                  spellCheck={false}
                  value={starCitizenPassphrase}
                  onChange={(e) => {
                    setStarCitizenPassphrase(e.target.value)
                    setStarCitizenPassphraseSaved(false)
                  }}
                  placeholder={t(
                    "Settings.Simulator.StarCitizen.PassphrasePlaceholder",
                  )}
                  className="w-44"
                />
                <Button
                  variant="outline"
                  size="sm"
                  disabled={starCitizenPassphrase.trim() === ""}
                  onClick={saveStarCitizenPassphrase}
                >
                  {t("Settings.Simulator.StarCitizen.PassphraseSave")}
                </Button>
              </div>
            </SettingsRow>
          </div>
        </div>
      </CardContent>
    </Card>
  )
}
