import { create } from "zustand"

// How a telemetry value reads in MobiFlight:
// number, bool (1 or 0), enum (its number), string, count (entries of a list),
// presence (1 while the game sends that part of the frame)
export type StarCitizenFieldDataType =
  | "number"
  | "bool"
  | "enum"
  | "string"
  | "count"
  | "presence"

export type StarCitizenFieldDefinition = {
  // field path in the telemetry frame, e.g. "vehicle.state.flight.state.gear"
  Path: string
  DataType: StarCitizenFieldDataType
  // for enums the numbers and their names, e.g. "1 = RETRACTED, 3 = DEPLOYED"
  Description: string
}

interface StarCitizenFieldState {
  fields: StarCitizenFieldDefinition[]
  setFields: (fields: StarCitizenFieldDefinition[]) => void
}

export const useStarCitizenFieldStore = create<StarCitizenFieldState>(
  (set) => ({
    fields: [],
    setFields: (fields) => set({ fields }),
  }),
)
