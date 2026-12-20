using UnityEngine;

namespace UnityMcp.Tools.Build
{
    /// <summary>
    /// 組み立て先（開いているシーン、またはプレハブアセットの中身）
    /// </summary>
    public interface IBuildTarget
    {
        /// <summary>パスで探す。空ならルート（シーンではnull）</summary>
        GameObject Find(string path);

        /// <summary>結果に返すパス。シーンでは '#ID' でも指定できる形、プレハブではルートからの相対パス</summary>
        string PathOf(GameObject go);

        /// <summary>作ったオブジェクトを組み立て先へ移す</summary>
        void Adopt(GameObject created, Transform parent);

        /// <summary>既存のオブジェクトを変更する前に呼ぶ</summary>
        void BeforeModify(GameObject go);

        void Delete(GameObject go);

        bool AllowsEventSystem { get; }
    }
}
