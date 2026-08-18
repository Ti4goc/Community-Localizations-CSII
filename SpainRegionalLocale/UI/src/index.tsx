import { ModRegistrar } from "cs2/modding";

// No custom UI needed - the game's own native Language dropdown lists all
// 4 regional languages directly (registered via LocalizationManager.AddLocale
// in Mod.cs), same as every other built-in language.
const register: ModRegistrar = () => {};

export default register;
