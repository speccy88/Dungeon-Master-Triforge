using Triforge.Api;
using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;
namespace ValboisDungeon;

public sealed partial class ValboisDungeonMod
{
    // Bruitages ponctuels de la copie locale. Aucun fichier sonore dans le mod.
    int nextNoise;
    void PlayEffects()
    {
        if (S.Time < nextNoise || !Game.Sound.AreEffectsOn || Game.Launch.Get("DM_SUBSTITUTES", "0") == "1")
            return;
        SoundEffect? effect = null;
        foreach (var pulse in S.Events)
        {
            if (pulse.Born != S.Time)
                continue;
            bool near = view.ScreenX(pulse.Pos) >= 0 && view.ScreenX(pulse.Pos) < view.Width &&
                view.ScreenY(pulse.Pos) >= 0 && view.ScreenY(pulse.Pos) < view.Height;
            if (pulse.Kind is Fx.Warning or Fx.Coin or Fx.Arrival)
            {
                effect = pulse.Kind == Fx.Warning ? SoundEffect.EnemyAlert :
                    pulse.Kind == Fx.Coin ? SoundEffect.RupeeCounter : SoundEffect.PoofIn;
                break;
            }
            if (!near)
                continue;
            effect = pulse.Kind switch
            {
                Fx.Dust => SoundEffect.Thud,
                Fx.Wood => SoundEffect.Bonk,
                Fx.Arrow => SoundEffect.ArrowShoot,
                Fx.Feathers => SoundEffect.WingFlap,
                Fx.Blow => SoundEffect.Clank,
                Fx.Shock or Fx.Ripple => SoundEffect.Spin,
                Fx.Sparks when mine.C[pulse.Pos].Job == null => SoundEffect.Tink,
                _ => effect
            };
        }
        if (effect != null)
        {
            Game.Sound.PlayEffect(effect.Value);
            nextNoise = S.Time + 3 * speed;
        }
    }
}
