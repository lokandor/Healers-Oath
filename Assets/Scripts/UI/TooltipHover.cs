using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class TooltipHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private TooltipPanel panel;
    private Spell spell;
    private SpellCaster caster;
    private StatusEffects.ActiveEffect effect;
    private int effectStacks;
    private bool hovered;

    public static TooltipHover AttachTo(Graphic graphic)
    {
        TooltipPanel panel = graphic.GetComponentInParent<TooltipPanel>();
        if (panel == null) return null;

        TooltipHover hover = graphic.gameObject.AddComponent<TooltipHover>();
        hover.panel = panel;
        graphic.raycastTarget = true;
        return hover;
    }

    public void SetSpell(Spell newSpell, SpellCaster newCaster)
    {
        if (spell == newSpell && caster == newCaster) return;

        spell = newSpell;
        caster = newCaster;
        if (hovered) RefreshPanel();
    }

    public void SetEffect(StatusEffects.ActiveEffect activeEffect)
    {
        if (effect == activeEffect && effectStacks == activeEffect.stacks) return;

        effect = activeEffect;
        effectStacks = activeEffect.stacks;
        if (hovered) RefreshPanel();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (eventData is ExtendedPointerEventData inputEvent && !(inputEvent.device is Mouse)) return;

        hovered = true;
        RefreshPanel();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (eventData is ExtendedPointerEventData inputEvent && !(inputEvent.device is Mouse)) return;

        ClearHover();
    }

    private void OnDisable() => ClearHover();

    private void ClearHover()
    {
        hovered = false;
        if (panel != null) panel.Hide(this);
    }

    private void RefreshPanel()
    {
        if (panel == null) return;

        if (spell != null) panel.ShowSpell(this, spell, caster);
        else if (effect != null) panel.ShowEffect(this, effect);
        else panel.Hide(this);
    }
}
