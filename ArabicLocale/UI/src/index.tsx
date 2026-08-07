import { ModRegistrar } from "cs2/modding";
import { RtlLayoutComponent } from "mods/rtl-layout";

const register: ModRegistrar = (moduleRegistry) => {
    moduleRegistry.append('Menu', RtlLayoutComponent);
    moduleRegistry.append('Game', RtlLayoutComponent);
    moduleRegistry.append('Editor', RtlLayoutComponent);
}

export default register;