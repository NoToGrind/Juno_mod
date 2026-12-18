using Terraria.ModLoader;

namespace Overwatch_Juno.Common.Systems
{
    /// <summary>Клавиша активации ультимейта (переназначается в Настройки → Управление).</summary>
    public class UltimateKeybindSystem : ModSystem
    {
        public static ModKeybind ActivateKey { get; private set; }

        public override void Load()
        {
            ActivateKey = KeybindLoader.RegisterKeybind(Mod, "Ultimate", "Z");
        }

        public override void Unload()
        {
            ActivateKey = null;
        }

        /// <summary>Название назначенной клавиши для подсказок в интерфейсе.</summary>
        public static string KeyName()
        {
            var keys = ActivateKey?.GetAssignedKeys();
            return keys != null && keys.Count > 0 ? keys[0] : "?";
        }
    }
}