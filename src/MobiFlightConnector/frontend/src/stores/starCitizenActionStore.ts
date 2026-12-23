import { create } from "zustand"

export type StarCitizenActionDefinition = {
  // stable engine action id, e.g. "v_deploy_landing_system"
  Name: string
  // category the game reports, e.g. "spaceship_general"
  Category: string
  // whether the action can be held for a number of milliseconds
  Holdable: boolean
}

interface StarCitizenActionState {
  actions: StarCitizenActionDefinition[]
  // false until the backend has answered once
  received: boolean
  setActions: (actions: StarCitizenActionDefinition[]) => void
}

// The list comes from the running game, not from the telemetry schema.
// It is empty while MobiFlight is not connected to the game or while
// "Game Telemetry Actions" is turned off in the game options.
export const useStarCitizenActionStore = create<StarCitizenActionState>(
  (set) => ({
    actions: [],
    received: false,
    setActions: (actions) => set({ actions, received: true }),
  }),
)
