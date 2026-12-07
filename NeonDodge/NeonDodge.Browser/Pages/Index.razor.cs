using Microsoft.JSInterop;
using Microsoft.Xna.Framework;
using System;

namespace NeonDodge_Browser.Pages
{
	public partial class Index
	{
		Game _game;

		protected override void OnAfterRender(bool firstRender)
		{
			base.OnAfterRender(firstRender);

			if (firstRender)
			{
				JsRuntime.InvokeAsync<object>("initRenderJS", DotNetObjectReference.Create(this));
			}
		}

		[JSInvokable]
		public void TickDotNet()
		{
			// init game
			if (_game == null)
			{
				_game = new NeonDodge_BrowserGame();
				_game.Run();
			}

			// run gameloop
			_game.Tick();
		}

	}
}
