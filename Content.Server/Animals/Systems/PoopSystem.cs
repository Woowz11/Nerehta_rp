using Content.Server.Actions;
using Content.Server.Animals.Components;
using Content.Server.Nutrition.Components;
using Content.Server.Popups;
using Content.Shared.Actions.ActionTypes;
using Content.Shared.Storage;
using Robust.Server.GameObjects;
using Robust.Shared.Audio;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server.Animals.Systems;

public sealed class PoopSystem : EntitySystem
{
    [Dependency] private readonly IRobustRandom _random = default!;
    [Dependency] private readonly IPrototypeManager _prototype = default!;
    [Dependency] private readonly ActionsSystem _actions = default!;
    [Dependency] private readonly PopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<PoopComponent, ComponentInit>(OnPoopComponentInit);
        SubscribeLocalEvent<PoopComponent, PoopActionEvent>(OnPoopAction);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        foreach (var poopplayer in EntityQuery<PoopComponent>())
        {
            //if (HasComp<ActorComponent>(poopplayer.Owner))
             //   return;

            poopplayer.AccumulatedFrametime += frameTime;

            //if (poopplayer.AccumulatedFrametime < poopplayer.CurrentEggLayCooldown)
             //   continue;

            poopplayer.AccumulatedFrametime -= poopplayer.CurrentEggLayCooldown;
            poopplayer.CurrentEggLayCooldown = _random.NextFloat(poopplayer.EggLayCooldownMin, poopplayer.EggLayCooldownMax);

            TryPoop(poopplayer.Owner, poopplayer);
        }
    }

    private void OnPoopComponentInit(EntityUid uid, PoopComponent component, ComponentInit args)
    {
        if (!_prototype.TryIndex<InstantActionPrototype>(component.EggLayAction, out var action))
            return;

        _actions.AddAction(uid, new InstantAction(action), uid);
        component.CurrentEggLayCooldown = _random.NextFloat(component.EggLayCooldownMin, component.EggLayCooldownMax);
    }

    private void OnPoopAction(EntityUid uid, PoopComponent component, PoopActionEvent args)
    {
        args.Handled = TryPoop(uid, component);
    }

    public bool TryPoop(EntityUid uid, PoopComponent? component)
    {
        if (!Resolve(uid, ref component))
            return false;

        if (TryComp<HungerComponent>(uid, out var hunger))
        {
            if (hunger.CurrentHunger < component.HungerUsage)
            {
                _popup.PopupEntity(Loc.GetString("action-popup-lay-egg-too-hungry"), uid, uid);
                return false;
            }

            hunger.CurrentHunger -= component.HungerUsage;
        }

        foreach (var ent in EntitySpawnCollection.GetSpawns(component.EggSpawn, _random))
        {
            Spawn(ent, Transform(uid).Coordinates);
        }

        SoundSystem.Play(component.EggLaySound.GetSound(), Filter.Pvs(uid), uid, component.EggLaySound.Params);
        _popup.PopupEntity(Loc.GetString("action-popup-lay-egg-user"), uid, uid);
        _popup.PopupEntity(Loc.GetString("action-popup-lay-egg-others", ("entity", uid)), uid, Filter.PvsExcept(uid), true);

        return true;
    }
}
