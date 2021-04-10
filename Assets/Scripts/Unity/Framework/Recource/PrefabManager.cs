using UnityEngine;
using System.Collections.Generic;
using goe.framework.util;

namespace goe.framework.resource
{
	//================================================
	//	@brief	プレハブ管理
	//	@note	
	//================================================
	public class PrefabManager : MonoBehaviourEx
	{	
		private static Dictionary<string, GameObject> prefabDictionary = new Dictionary<string, GameObject>();

		//================================================
		//	@brief	
		//	@note	
		//================================================
		public static GameObject Instanciate(string prefabPath, GameObject parent)
		{
			GameObject prefab = null;
			if( !prefabDictionary.TryGetValue(prefabPath,out prefab) )
			{
				prefab = Resources.Load( prefabPath ) as GameObject;
				//prefabDictionary[prefabPath] = prefab;
			}
			if( prefab != null )
			{
				var clone = prefab.Clone(parent);
				clone.SetActive( false );

//				clone.transform.localPosition = prefab.transform.localPosition;
//				clone.transform.localRotation = prefab.transform.localRotation;
//				clone.transform.localScale = prefab.transform.localScale;

				var trs = clone.GetComponent<RectTransform>();
				if( trs != null )
					trs.sizeDelta = prefab.GetComponent<RectTransform>().sizeDelta;
			}
			return null;
		}

		//================================================
		//	@brief	
		//	@note	
		//================================================
		public static T Instanciate<T>(string prefabPath, GameObject parent)
			where T : Component
		{
			var clone = Instanciate(prefabPath, parent);
			if( clone != null )
			{
				return clone.GetComponent<T>();
			}
			return null;
		}

#if false
		//================================================
		//	@brief	
		//	@note	
		//================================================
		public delegate void OnAsyncLoadEnd<T>(T component) where T : Component;
		public IEnumerator InstanciateAsync<T>(string prefabPath, GameObject parent, OnAsyncLoadEnd<T> onAsyncLoadEnd )
			where T : Component
		{
			
			var resReq = Resources.LoadAsync<GameObject>( prefabPath );
			// 終わるまで待つ 
			while( !resReq.isDone )
			{
				Debug.Log ("Loading progress:" + resReq.progress.ToString ());
				yield return null;
			}
			var prefab = resReq.asset as GameObject;
			var clone = prefab.Clone(parent);
			clone.SetActive( false );
			{
				var components = clone.GetComponentsInChildren<MonoBehaviourEx>(true);
				foreach(var component in components)
				{
					component.OnLoad();
				}
			}
			onAsyncLoadEnd( clone.GetComponent<T>() );
		}
#endif
	}
}
