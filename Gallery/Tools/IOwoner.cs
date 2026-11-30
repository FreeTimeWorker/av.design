using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AvGallery.Tools
{
    public interface IOwoner<TOwner>
    {
        TOwner? Owner { get; set; }
    }
    public static class IOwnerExtensions
    {
        //public static TOwner GetOwner<TOwner>(this IOwoner<TOwner> owner)
        //{
        //    return owner.Owner;
        //}
        public static void SetOwner<TItem, TOwner>(this IEnumerable<TItem> items, TOwner owner) where TItem : IOwoner<TOwner>
        {
            foreach (var item in items)
            {
                item.Owner = owner;
            }
        }

        public static void SetOwner<TItem, TOwner>(this TItem item, TOwner owner) where TItem : IOwoner<TOwner>
        {
            item.Owner = owner;
        }
    }
}
