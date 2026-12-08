using System;
using System.Collections.Generic;
using MineDemo.Mining;
using MineDemo.Progression;
using UnityEngine;

namespace MineDemo.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerInventory : MonoBehaviour
    {
        [Serializable]
        public sealed class ResourceStack
        {
            [SerializeField] private ResourceDefinition item;
            [SerializeField] private int quantity;
            public ResourceDefinition Item => item;
            public int Quantity => quantity;
            internal ResourceStack(ResourceDefinition resource,int amount){item=resource;quantity=amount;}
        }
        private CarriedInventory bag;
        private CarriedInventory Bag => bag ?? (bag=GameSession.EnsureInstance().Inventory);
        public IReadOnlyList<ResourceStack> Items => Bag.Items;
        internal IReadOnlyList<ResourceStack> MiningItems => Bag.MiningItems;
        public int MaxCapacity => Bag.ResourceUnitCapacity;
        public int UsedCapacity => Bag.Used;
        public int RemainingCapacity => Bag.Remaining;
        public bool IsFull => RemainingCapacity==0;
        public event Action Changed;
        private void OnEnable(){Bag.Changed+=Publish;}
        private void OnDisable(){if(bag!=null)bag.Changed-=Publish;}
        private void Publish()=>Changed?.Invoke();
        public int GetQuantity(ResourceDefinition resource)=>resource!=null?Bag.GetQuantity(resource.Id):0;
        public bool TryRemoveItem(ResourceDefinition resource,int quantity)=>Bag.TryRemove(resource,quantity);
        public int AddItem(ResourceDefinition resource,int requestedQuantity)=>Bag.Add(resource,requestedQuantity);
    }
}
