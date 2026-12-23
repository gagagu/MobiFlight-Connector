import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import SectionHeadline from "@/components/wizard/common/SectionHeadline"
import WizardSection from "@/components/wizard/common/WizardSection"
import {
  PresetListItemProps,
  VirtualPresetList,
} from "@/components/wizard/common/VirtualPresetList"
import messageExchange from "@/lib/messageExchange"
import {
  presetRelevance,
  SearchablePreset,
  searchTerms,
} from "@/lib/presetSearch"
import { cn } from "@/lib/utils"
import {
  StarCitizenActionDefinition,
  useStarCitizenActionStore,
} from "@/stores/starCitizenActionStore"
import { StarCitizenInputAction } from "@/types/config"
import { IconClipboard, IconClipboardCheck, IconX } from "@tabler/icons-react"
import { useEffect, useMemo, useState } from "react"
import { useTranslation } from "react-i18next"

// the game limits a hold to 10 seconds
export const MAX_HOLD_MS = 10000

// A game action with the fields the shared preset search reads
type StarCitizenActionPreset = StarCitizenActionDefinition & SearchablePreset

// Asks the backend for the list. The backend also asks the game again,
// in case "Game Telemetry Actions" was turned on in the meantime.
const requestActions = () =>
  messageExchange.publish({
    key: "CommandRefreshPresets",
    payload: { type: "starcitizen-actions" },
  })

// The whole list as tab-separated text, which Excel splits into columns on paste
const actionsAsTable = (
  actions: StarCitizenActionDefinition[],
  header: string,
  holdableText: string,
) =>
  [
    header,
    ...actions.map((a) =>
      [a.Name, a.Category, a.Holdable ? holdableText : ""].join("\t"),
    ),
  ].join("\r\n")

const StarCitizenActionListItem = ({
  preset,
  isSelected,
  setSelectedPreset,
}: PresetListItemProps<StarCitizenActionPreset>) => {
  const { t } = useTranslation("wizard")
  return (
    <div
      role="listitem"
      className={cn(
        "bg-accent/25 hover:bg-accent/50 border-background flex cursor-pointer flex-row justify-between gap-2 rounded-md border-2 px-2 pt-0.5 pb-1.5",
        isSelected && "bg-primary/20 border-primary border-2",
      )}
      onClick={() => setSelectedPreset(preset)}
    >
      <div className="flex w-2/3 flex-col">
        <div className="truncate font-mono text-sm font-semibold">
          {preset.Name}
        </div>
        <div className="text-muted-foreground truncate text-sm">
          {preset.Category}
        </div>
      </div>
      {preset.Holdable && (
        <div className="text-muted-foreground w-1/3 truncate text-right text-sm">
          {t("ConfigWizard.Input.InputActions.StarCitizen.Holdable")}
        </div>
      )}
    </div>
  )
}

export type StarCitizenInputActionPanelProps = {
  variant: "summary" | "details"
  config: StarCitizenInputAction
  onConfigChange?: (config: StarCitizenInputAction) => void
}

const StarCitizenInputActionPanel = ({
  variant,
  config,
  onConfigChange,
}: StarCitizenInputActionPanelProps) => {
  const { t } = useTranslation("wizard")
  const { actions, received } = useStarCitizenActionStore()
  const [search, setSearch] = useState("")
  const [copied, setCopied] = useState(false)

  const actionName = config.ActionName ?? ""
  const holdMs = config.HoldMs ?? 0

  // the list depends on the game, so it is asked for each time the editor opens
  const isDetails = variant === "details"
  useEffect(() => {
    if (isDetails) requestActions()
  }, [isDetails])

  const presets = useMemo(
    () =>
      actions.map(
        (a): StarCitizenActionPreset => ({
          ...a,
          label: a.Name.replace(/_/g, " "),
          description: a.Category.replace(/_/g, " "),
          code: a.Name,
        }),
      ),
    [actions],
  )

  if (variant === "summary") {
    return (
      <div className="flex grow flex-col gap-1">
        <Label htmlFor="starcitizen-action-summary">
          {t("ConfigWizard.Input.InputActions.StarCitizen.ActionLabel")}:
        </Label>
        <div id="starcitizen-action-summary" className="font-mono text-sm">
          {actionName ||
            t("ConfigWizard.Input.InputActions.StarCitizen.NoActionSelected")}
          {actionName && holdMs > 0 && ` (${holdMs} ms)`}
        </div>
      </div>
    )
  }

  const copyList = () => {
    navigator.clipboard.writeText(
      actionsAsTable(
        actions,
        t("ConfigWizard.Input.InputActions.StarCitizen.CopyHeader"),
        t("ConfigWizard.Input.InputActions.StarCitizen.Holdable"),
      ),
    )
    setCopied(true)
    setTimeout(() => setCopied(false), 2000)
  }

  const update = (changes: Partial<StarCitizenInputAction>) =>
    onConfigChange?.({ ...config, ...changes })

  const selectAction = (action: StarCitizenActionDefinition) =>
    // a hold is only allowed for holdable actions
    update({ ActionName: action.Name, HoldMs: action.Holdable ? holdMs : 0 })

  const terms = searchTerms(search)
  // relevance per preset, computed once per render; empty while not searching
  const relevance = new Map(
    terms.length > 0 ? presets.map((p) => [p, presetRelevance(p, terms)]) : [],
  )
  const filteredPresets =
    terms.length === 0
      ? presets
      : presets
          .filter((p) => (relevance.get(p) ?? 0) > 0)
          .sort((a, b) => (relevance.get(b) ?? 0) - (relevance.get(a) ?? 0))

  const definition = actions.find((a) => a.Name === actionName)
  // only warn once the game has sent a list, otherwise every name would look unknown
  const isUnknownAction = actionName !== "" && actions.length > 0 && !definition
  const canHold = definition?.Holdable ?? false

  return (
    <div className="flex flex-col gap-4">
      <WizardSection>
        <SectionHeadline
          title={t("ConfigWizard.Input.InputActions.StarCitizen.ListTitle")}
          description={t(
            "ConfigWizard.Input.InputActions.StarCitizen.ListDescription",
          )}
        />
        {actions.length > 0 ? (
          <div className="flex flex-col gap-1">
            <Input
              placeholder={t(
                "ConfigWizard.Input.InputActions.StarCitizen.FilterPlaceholder",
              )}
              data-testid="starcitizen-action-filter"
              value={search}
              onChange={(e) => setSearch(e.target.value)}
            />
            <div className="flex flex-row items-center justify-between">
              <div role="status" className="px-2 py-2 text-sm">
                {t("ConfigWizard.Input.InputActions.StarCitizen.Found", {
                  count: filteredPresets.length,
                })}
              </div>
              <div className="flex flex-row items-center gap-1">
                {search && (
                  <Button
                    size={"sm"}
                    className="w-fit px-2 py-0"
                    variant="ghost"
                    onClick={() => setSearch("")}
                  >
                    <IconX />
                    <span className="py-0 text-sm">
                      {t("Dialog.General.ResetFilters")}
                    </span>
                  </Button>
                )}
                <Button
                  size={"sm"}
                  className="w-fit px-2 py-0"
                  variant="ghost"
                  data-testid="starcitizen-copy-list"
                  title={t(
                    "ConfigWizard.Input.InputActions.StarCitizen.CopyListHint",
                  )}
                  onClick={copyList}
                >
                  {copied ? <IconClipboardCheck /> : <IconClipboard />}
                  <span className="py-0 text-sm">
                    {copied
                      ? t("ConfigWizard.Input.InputActions.StarCitizen.Copied")
                      : t(
                          "ConfigWizard.Input.InputActions.StarCitizen.CopyList",
                        )}
                  </span>
                </Button>
              </div>
            </div>
            {filteredPresets.length > 0 ? (
              <VirtualPresetList<StarCitizenActionPreset>
                presets={filteredPresets}
                selectedId={actionName || null}
                getPresetId={(preset) => preset.Name}
                setSelectedPreset={(preset) => preset && selectAction(preset)}
                ListItem={StarCitizenActionListItem}
              />
            ) : (
              <div className="text-muted-foreground text-sm">
                {t(
                  "ConfigWizard.Input.InputActions.StarCitizen.FilterNoResults",
                )}
              </div>
            )}
          </div>
        ) : (
          <div className="flex flex-col gap-2">
            <div
              className="text-muted-foreground text-sm"
              data-testid="starcitizen-no-actions"
            >
              {received
                ? t("ConfigWizard.Input.InputActions.StarCitizen.NoActions")
                : t("ConfigWizard.Input.InputActions.StarCitizen.Loading")}
            </div>
            <Button
              variant="outline"
              className="w-fit"
              onClick={() => requestActions()}
            >
              {t("ConfigWizard.Input.InputActions.StarCitizen.Refresh")}
            </Button>
          </div>
        )}
      </WizardSection>

      <WizardSection>
        <SectionHeadline
          title={t("ConfigWizard.Input.InputActions.StarCitizen.DetailsTitle")}
          description={t(
            "ConfigWizard.Input.InputActions.StarCitizen.DetailsDescription",
          )}
        />
        <div className="flex flex-col gap-2">
          <Label htmlFor="starcitizen-action-name">
            {t("ConfigWizard.Input.InputActions.StarCitizen.ActionLabel")}
          </Label>
          <Input
            id="starcitizen-action-name"
            data-testid="starcitizen-action-name"
            className="font-mono text-sm"
            spellCheck={false}
            placeholder="v_deploy_landing_system"
            value={actionName}
            onChange={(e) => update({ ActionName: e.target.value.trim() })}
          />
          {isUnknownAction && (
            <div
              role="alert"
              className="text-sm text-amber-600 dark:text-amber-400"
            >
              {t("ConfigWizard.Input.InputActions.StarCitizen.UnknownAction")}
            </div>
          )}

          {(canHold || holdMs > 0) && (
            <div className="flex flex-row items-center gap-2">
              <Label htmlFor="starcitizen-hold-ms">
                {t("ConfigWizard.Input.InputActions.StarCitizen.HoldLabel")}
              </Label>
              <Input
                id="starcitizen-hold-ms"
                data-testid="starcitizen-hold-ms"
                className="w-24"
                type="number"
                min={0}
                max={MAX_HOLD_MS}
                value={holdMs}
                onChange={(e) => {
                  const value = parseInt(e.target.value) || 0
                  update({
                    HoldMs: Math.min(Math.max(value, 0), MAX_HOLD_MS),
                  })
                }}
              />
              <span className="text-sm">ms</span>
            </div>
          )}
          {!canHold && holdMs > 0 && definition && (
            <div
              role="alert"
              className="text-sm text-amber-600 dark:text-amber-400"
            >
              {t("ConfigWizard.Input.InputActions.StarCitizen.HoldNotAllowed")}
            </div>
          )}
        </div>
      </WizardSection>
    </div>
  )
}

export default StarCitizenInputActionPanel
