using GameData.Core.Collections.NightSceneUtility;

namespace MetaMystia;

public interface ISpellEx
{
    public abstract string OnGettingSpellOwnerIdentifier();
    public abstract Il2CppSystem.Collections.IEnumerator OnNegativeBuffExecute(SpellExecutionContext spellExecutionContext);
    public abstract Il2CppSystem.Collections.IEnumerator OnPositiveBuffExecute(SpellExecutionContext spellExecutionContext);
    public abstract Il2CppSystem.Collections.IEnumerator OnLeaveBuffExecute(SpellExecutionContext spellExecutionContext);
}
