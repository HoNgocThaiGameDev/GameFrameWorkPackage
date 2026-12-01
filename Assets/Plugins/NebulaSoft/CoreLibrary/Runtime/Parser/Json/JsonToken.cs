using UnityEngine;
using System.Collections;

namespace NebulaSoft.CoreLibrary.Parser
{
	[UnityEngine.Scripting.APIUpdating.MovedFrom(true, "VoxelBusters.CoreLibrary.Parser", "VoxelBusters.CoreLibrary.Parser", "JsonToken")]
	public enum JsonToken
	{
		CurlyOpenBracket	= 0,

		CurlyCloseBracket,

		SquareOpenBracket,

		SquareCloseBracket,

		Colon,

		Comma,

		String,

		Number,

		WhiteSpace,

		True,

		False,

		Null,

		None,
	}
}