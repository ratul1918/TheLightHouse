using System.Collections.Generic;
using UnityEngine;
namespace TheLightHouse {
public sealed class Inventory : MonoBehaviour {
readonly HashSet<string> items=new();
public IEnumerable<string> Items=>items;
void OnEnable()=>GameEvents.ItemCollected+=Collect;
void OnDisable()=>GameEvents.ItemCollected-=Collect;
void Collect(ItemCollectedEvent e){if(e.Id!=CampaignAxeEquipment.ItemId)items.Add(e.Id);}
public bool Consume(string id)
{
    if (!items.Remove(id)) return false;
    GameEvents.RaiseItemConsumed(id);
    return true;
}
public bool Contains(string id)=>items.Contains(id);
public void Restore(IEnumerable<string> ids){items.Clear();if(ids==null)return;foreach(var id in ids)if(id!=CampaignAxeEquipment.ItemId)items.Add(id);}
}}
