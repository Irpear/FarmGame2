using UnityEngine;
using UnityEngine.EventSystems;

// Staat op de knop over de winkelier heen. Is hij vandaag een alien, dan giechelt hij als je op hem tikt.
public class ShopkeeperTap : MonoBehaviour, IPointerDownHandler
{
    public void OnPointerDown(PointerEventData eventData) => Shopkeeper.GiggleIfAlien();
}
