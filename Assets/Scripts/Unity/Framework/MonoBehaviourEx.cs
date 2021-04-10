using UnityEngine;
using UnityEngine.Events;
using System.Collections;
using System.Collections.Generic;


namespace goe.framework.util
{
	/// <summary>
	/// 拡張MonoBehavior
	/// </summary>
	public class MonoBehaviourEx : MonoBehaviour
	{
		/// <summary>
		/// 
		/// </summary>
		public virtual void OnResourcesLoad()
		{
		}

		/// <summary>
		/// 
		/// </summary>
		public virtual void OnPrefabClone()
		{
		}

		/// <summary>
		/// インスタンス化時
		/// </summary>
		public virtual void OnInstanciate()
		{
		}

		/// <summary>
		/// アクティブ状態?
		/// </summary>
		/// <returns>アクティブ状態?</returns>
		public bool IsActive()
		{
			return gameObject.activeSelf;
		}


		/// <summary>
		/// アクティブ状態設定
		/// </summary>
		/// <param name="b">状態</param>
		public virtual void SetActive(bool b)
		{
			if (IsActive() != b)
			{
				gameObject.SetActive(b);
			}
		}

		/// <summary>
		/// 有効化
		/// </summary>
		public virtual void Enable()
		{
			SetActive(true);
		}

		/// <summary>
		/// 無効化
		/// </summary>
		public virtual void Disable()
		{
			SetActive(false);
		}

		/// <summary>
		/// 表示する
		/// </summary>
		public virtual void Show()
		{
			Enable();
			if (GetComponent<Renderer>() != null)
			{
				GetComponent<Renderer>().enabled = true;
			}
		}

		/// <summary>
		/// 非表示にする
		/// </summary>
		public virtual void Hide()
		{
			if (GetComponent<Renderer>() != null)
			{
				GetComponent<Renderer>().enabled = false;
			}
		}

		/// <summary>
		/// 表示
		/// </summary>
		public virtual bool visible
		{
			get
			{
				return GetComponent<Renderer>().enabled;
			}
			set
			{
				GetComponent<Renderer>().enabled = value;
			}
		}

		/// <summary>
		/// 遅延実行
		/// </summary>
		/// <param name="duration"></param>
		/// <param name="action"></param>
		/// <returns></returns>
		public IEnumerator delay(float duration, System.Action action)
		{
			yield return new WaitForSeconds(duration);
			if (action != null)
			{
				action();
			}
		}
	}
}
