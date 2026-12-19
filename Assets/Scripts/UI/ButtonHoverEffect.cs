using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ButtonHoverEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{

  [SerializeField] private Image hoverFlowers;

  public void OnPointerEnter(PointerEventData eventData)
  {
    if (hoverFlowers == null) return;
    hoverFlowers.enabled = true;
  }

  public void OnPointerExit(PointerEventData eventData)
  {
    if (hoverFlowers == null) return;
    hoverFlowers.enabled = false;
  }
}