using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using goe.framework.util;

//================================================
//	@brief	
//	@note	
//================================================
public class Html : MonoBehaviourEx
{
	public	delegate	void							ReqEndFunc( WWW www );
	public				ReqEndFunc						m_ReqEndFunc;								// フェード終了時のコールバック関数 
	public ReqEndFunc	reqEnd
	{
		get { return m_ReqEndFunc;}
		set { m_ReqEndFunc = value; }
	}

	// シングルトンインスタンス
	private static Html m_Instance = null;
	public static Html Instance
	{
		get { return m_Instance;}
		set { m_Instance = value; }
	}

	private	bool		m_IsBusy = false;
	public bool IsBusy
	{
		set { m_IsBusy = value; }
		get { return m_IsBusy; }
	}

	private	WWW			m_Www;
	public WWW Www
	{
		set { m_Www = value; }
		get { return m_Www; }
	}

	void Awake()
	{
		m_Instance = this;
	}


	public WWW GET( string url )
	{
		m_IsBusy = true;

		WWW www = new WWW( url );
		StartCoroutine( WaitForRequest( www ) );
		return www;
	}

	public WWW POST( string url , Dictionary<string,string> post )
	{
		m_IsBusy = true;

		WWWForm form = new WWWForm();
		foreach( KeyValuePair<string,string> post_arg in post )
		{
		   form.AddField( post_arg.Key , post_arg.Value );
		}

		WWW www = new WWW( url , form );
		StartCoroutine( WaitForRequest( www ) );
		return www;
	}

	private IEnumerator WaitForRequest( WWW www )
	{
		yield return www;

		// check for errors
		if( www.error == null )
		{
//			Debug.Log( "WWW Ok!: " + www.text );
		}
		else
		{
			Debug.Log( "WWW Error: "+ www.error );
		}
		m_Www = www;
		m_IsBusy = false;

		if( m_ReqEndFunc != null )
			m_ReqEndFunc( m_Www );
	}
}

