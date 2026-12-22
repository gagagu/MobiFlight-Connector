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
  StarCitizenFieldDefinition,
  useStarCitizenFieldStore,
} from "@/stores/starCitizenFieldStore"
import { StarCitizenSource } from "@/types/config"
import { IconX } from "@tabler/icons-react"
import { useEffect, useMemo, useState } from "react"
import { useTranslation } from "react-i18next"

// A telemetry value with the fields the shared preset search reads
type StarCitizenFieldPreset = StarCitizenFieldDefinition & SearchablePreset

// The list comes from the telemetry schema the backend was built with.
const requestFields = () =>
  messageExchange.publish({
    key: "CommandRefreshPresets",
    payload: { type: "starcitizen" },
  })

// "vehicle.state.shields.faces[1]" and "...faces[0]" are the same entry of the list:
// the list shows the first entry of a repeated field as the template for all of them.
const toListPath = (path: string) => path.replace(/\[\d+\]/g, "[0]")

const StarCitizenFieldListItem = ({
  preset,
  isSelected,
  setSelectedPreset,
}: PresetListItemProps<StarCitizenFieldPreset>) => {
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
          {preset.Path}
        </div>
        <div className="text-muted-foreground truncate text-sm">
          {preset.Description}
        </div>
      </div>
      <div className="text-muted-foreground w-1/3 truncate text-right text-sm">
        {t(`ConfigWizard.Source.StarCitizen.Types.${preset.DataType}`)}
      </div>
    </div>
  )
}

type StarCitizenFieldListProps = {
  selectedPath: string | null
  onFieldChange: (field: StarCitizenFieldDefinition) => void
}

const StarCitizenFieldList = ({
  selectedPath,
  onFieldChange,
}: StarCitizenFieldListProps) => {
  const { t } = useTranslation("wizard")
  const { fields } = useStarCitizenFieldStore()
  const [search, setSearch] = useState("")

  // The list does not change while MobiFlight runs, so it is requested once.
  const fieldsAvailable = fields.length > 0
  useEffect(() => {
    if (!fieldsAvailable) requestFields()
  }, [fieldsAvailable])

  // the order of the schema keeps related values together, so it is not sorted
  const presets = useMemo(
    () =>
      fields.map(
        (f): StarCitizenFieldPreset => ({
          ...f,
          label: f.Path.replace(/[._]/g, " "),
          description: f.Description,
          code: f.Path,
        }),
      ),
    [fields],
  )

  const terms = searchTerms(search)
  // relevance per preset, computed once per render; empty while not searching
  const relevance = new Map(
    terms.length > 0 ? presets.map((p) => [p, presetRelevance(p, terms)]) : [],
  )

  // search results are sorted by relevance, the stable sort keeps
  // the schema order for values of equal relevance
  const filteredPresets =
    terms.length === 0
      ? presets
      : presets
          .filter((p) => (relevance.get(p) ?? 0) > 0)
          .sort((a, b) => (relevance.get(b) ?? 0) - (relevance.get(a) ?? 0))

  return (
    <WizardSection>
      <SectionHeadline
        title={t("ConfigWizard.Source.StarCitizen.ListTitle")}
        description={t("ConfigWizard.Source.StarCitizen.ListDescription")}
      />
      {fieldsAvailable && (
        <div className="flex flex-col gap-1">
          <Input
            placeholder={t("ConfigWizard.Source.StarCitizen.FilterPlaceholder")}
            data-testid="starcitizen-field-filter"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
          />
          <div className="flex flex-row items-center justify-between">
            <div role="status" className="px-2 py-2 text-sm">
              {t("ConfigWizard.Source.StarCitizen.Found", {
                count: filteredPresets.length,
              })}
            </div>
            {filteredPresets.length > 0 && search && (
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
          </div>

          {filteredPresets.length > 0 ? (
            <div className="flex flex-col gap-2">
              <VirtualPresetList<StarCitizenFieldPreset>
                presets={filteredPresets}
                selectedId={selectedPath ? toListPath(selectedPath) : null}
                getPresetId={(preset) => preset.Path}
                setSelectedPreset={(preset) => preset && onFieldChange(preset)}
                ListItem={StarCitizenFieldListItem}
              />
            </div>
          ) : (
            <div className="text-muted-foreground text-sm">
              {t("ConfigWizard.Source.StarCitizen.FilterNoResults")}
            </div>
          )}
        </div>
      )}
      {!fieldsAvailable && (
        <div className="flex flex-col gap-2">
          <div className="text-muted-foreground text-sm">
            {t("ConfigWizard.Source.StarCitizen.NoFieldsAvailable")}
          </div>
          <Button variant="outline" onClick={() => requestFields()}>
            {t("ConfigWizard.Source.StarCitizen.Refresh")}
          </Button>
        </div>
      )}
    </WizardSection>
  )
}

export type StarCitizenFieldPanelProps = {
  variant: "summary" | "details"
  source: StarCitizenSource
  onSourceChange?: (source: StarCitizenSource) => void
}

export const StarCitizenFieldPanel = ({
  variant,
  source,
  onSourceChange,
}: StarCitizenFieldPanelProps) => {
  const { t } = useTranslation("wizard")
  const { fields } = useStarCitizenFieldStore()
  const path = source.StarCitizenField.Path || null

  const setPath = (newPath: string) =>
    onSourceChange?.({
      ...source,
      StarCitizenField: { ...source.StarCitizenField, Path: newPath },
    })

  if (variant === "summary") {
    return (
      <div className="flex grow flex-col gap-1">
        <Label htmlFor="starcitizen-path-summary">
          {t("ConfigWizard.Source.StarCitizen.PathLabel")}:
        </Label>
        <div id="starcitizen-path-summary" className="font-mono text-sm">
          {path ?? t("ConfigWizard.Source.StarCitizen.NoFieldSelected")}
        </div>
      </div>
    )
  }

  // what the selected value reads as, e.g. the numbers of an enum
  const definition = path
    ? fields.find((f) => f.Path === toListPath(path))
    : undefined
  // only warn once the list is there, otherwise every path would look unknown
  const isUnknownPath = Boolean(path) && fields.length > 0 && !definition

  return (
    <div className="flex flex-col gap-4">
      <StarCitizenFieldList
        selectedPath={path}
        onFieldChange={(field) => setPath(field.Path)}
      />
      <WizardSection>
        <SectionHeadline
          title={t("ConfigWizard.Source.StarCitizen.PathTitle")}
          description={t("ConfigWizard.Source.StarCitizen.PathDescription")}
        />
        <div className="flex flex-col gap-2">
          <Label htmlFor="starcitizen-path">
            {t("ConfigWizard.Source.StarCitizen.PathLabel")}
          </Label>
          <Input
            id="starcitizen-path"
            className="rounded border p-2 font-mono text-sm"
            data-testid="starcitizen-path"
            onChange={(e) => setPath(e.target.value.trim())}
            placeholder={t("ConfigWizard.Source.StarCitizen.PathPlaceholder")}
            value={path ?? ""}
            spellCheck={false}
          />
          {definition && (
            <div
              className="text-muted-foreground text-sm"
              data-testid="starcitizen-field-info"
            >
              {t(
                `ConfigWizard.Source.StarCitizen.Types.${definition.DataType}`,
              )}
              {definition.Description && `: ${definition.Description}`}
            </div>
          )}
          {isUnknownPath && (
            <div
              role="alert"
              className="text-sm text-amber-600 dark:text-amber-400"
            >
              {t("ConfigWizard.Source.StarCitizen.UnknownPath")}
            </div>
          )}
        </div>
      </WizardSection>
    </div>
  )
}

export default StarCitizenFieldPanel
