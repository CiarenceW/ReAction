using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace ReActionPlugin
{
	public static partial class ReAction
	{
		[SkipHotload] static readonly CodeToStringDelegate CodeToString = typeof( Sandbox.UI.Panel ).Assembly.GetType( "Sandbox.Engine.KeyTranslation" ).GetMethod( "CodeToString", BindingFlags.Static | BindingFlags.NonPublic ).CreateDelegate<CodeToStringDelegate>();
		[SkipHotload] static readonly GetKeyDisplayNameDelegate GetKeyDisplayName = typeof( Sandbox.UI.Panel ).Assembly.GetType( "Sandbox.Engine.KeyTranslation" ).GetMethod( "GetKeyDisplayName", BindingFlags.Static | BindingFlags.NonPublic ).CreateDelegate<GetKeyDisplayNameDelegate>();
		[SkipHotload] static readonly StringToCodeDelegate StringToCode = typeof( Sandbox.UI.Panel ).Assembly.GetType( "Sandbox.Engine.KeyTranslation" ).GetMethod( "StringToButtonCode", BindingFlags.Static | BindingFlags.NonPublic ).CreateDelegate<StringToCodeDelegate>();

		/// <summary>
		/// Gets the internal engine name for the key
		/// </summary>
		public static string GetEngineString( this ButtonCode buttonCode ) => CodeToString( buttonCode );

		/// <summary>
		/// Gets the locale key name for your keyboard, for example, on QWERTY "W" will return "W", but on AZERTY "W" will return "Z"
		/// </summary>
		/// <param name="buttonCode"></param>
		/// <returns>The locale key name for your keyboard, or null, depending on the key</returns>
		public static string GetKeyDisplay( this ButtonCode buttonCode ) => GetKeyDisplayName( buttonCode );

		/// <summary>
		/// Returns <see cref="GetKeyDisplay(ButtonCode)"/> or <see cref="GetEngineString(ButtonCode)"/> if the former is null.
		/// </summary>
		/// <param name="buttonCode"></param>
		/// <returns></returns>
		public static string GetString( this ButtonCode buttonCode ) => string.IsNullOrWhiteSpace( GetKeyDisplayName( buttonCode ) ) ? CodeToString( buttonCode ) : GetKeyDisplayName( buttonCode );

		public static ButtonCode GetCodeForString( string keyName ) => StringToCode( keyName );

		const short k_JoystickAxisMin = short.MinValue;
		const short k_JoystickAxisMax = short.MaxValue;

		unsafe static delegate* unmanaged< nint, int > SDL_GetNumGamepadTouchpadsDelegate = (delegate* unmanaged< nint, int >)NativeLibrary.GetExport( SDLLibHandle, "SDL_GetNumGamepadTouchpads" );

		unsafe static delegate* unmanaged< nint, int, int > SDL_GetNumGamepadTouchpadFingerDelegate = (delegate* unmanaged< nint, int, int >)NativeLibrary.GetExport( SDLLibHandle, "SDL_GetNumGamepadTouchpadFingers" );

		unsafe static delegate* unmanaged< nint, int, int, bool*, float*, float*, float*, bool > SDL_GetGamepadTouchpadFingerDelegate = (delegate* unmanaged< nint, int, int, bool*, float*, float*, float*, bool >)NativeLibrary.GetExport( SDLLibHandle, "SDL_GetGamepadTouchpadFinger" );

		static nint SDLLibHandle 
		{
			get
			{
				if (field == nint.Zero )
				{
					string nativeFolder = string.Empty;
					string sdlName = string.Empty;

					if ( RuntimeInformation.IsOSPlatform( OSPlatform.Linux ) )
					{
						nativeFolder = "linuxsteamrt64";
						sdlName = "libSDL3.so";
					}
					else if ( RuntimeInformation.IsOSPlatform( OSPlatform.Windows ) )
					{
						nativeFolder = "win64";
						sdlName = "SDL3.dll";
					}
					else if ( RuntimeInformation.IsOSPlatform( OSPlatform.OSX ) )
					{
						nativeFolder = "osxarm64";
						sdlName = "libSDL3.dylib";
					}
					else if ( RuntimeInformation.IsOSPlatform( OSPlatform.FreeBSD ) )
					{
						nativeFolder = "no";
						sdlName = "poop!!";

						return nint.Zero;
					}

					//On linux, if you try to find the SDL3 library via Process.GetCurrentProcess().Modules, and then get its BaseAddress, it'll return an invalid address (which changes everytime)
					//I guess this is the safest way to do it, probably fastest too
					//I wish there was a nice and cool Application.MainFolder or some shit
					//that way I wouldn't have to get fucking typeof(Application).Assembly.Location
					field = NativeLibrary.Load( Path.Combine( Path.GetDirectoryName( typeof( Application ).Assembly.Location ), "..", nativeFolder, sdlName ) );
				}

				return field;
			} 
		}

#pragma warning disable IDE1006 // Naming Styles
		[ConCmd]
		static void debug_sdl_touchpad_bindings()
		{
			ReActionLogger.Info( $"SDL handle: {SDLLibHandle}" );
		}

		[ConCmd]
		static void debug_log_touchpads()
		{
			foreach ( var controller in Controller.All )
			{
				ReActionLogger.Info( $"{controller.Name} - id: {controller.DeviceId}" );
				ReActionLogger.Info( $"touchpads: {controller.GetTouchpadCount()}" );

				for ( int touchpadIndex = 0; touchpadIndex < controller.GetTouchpadCount(); touchpadIndex++ )
				{
					ReActionLogger.Info( $"touchpad {touchpadIndex} max fingers: {controller.GetMaxTouchpadFingers( touchpadIndex )}" );

					for ( int fingerIndex = 0; fingerIndex < controller.GetMaxTouchpadFingers( touchpadIndex ); fingerIndex++ )
					{
						var data = controller.GetTouchpadData( touchpadIndex, fingerIndex );

						ReActionLogger.Info( $"finger {fingerIndex} - down?: {data.down}, x: {data.x}, x delta: {data.deltaX}, y: {data.y}, y delta: {data.deltaY}, pressure: {data.pressure}" );
					}
				}
			}
		}
#pragma warning restore IDE1006 // Naming Styles


		internal static int SDL_GetNumGamepadTouchpads( nint gamepad )
		{
			unsafe
			{
				return SDL_GetNumGamepadTouchpadsDelegate( gamepad );
			}
		}

		internal static int SDL_GetNumGamepadTouchpadFingers( nint gamepad, int touchpad )
		{
			unsafe
			{
				return SDL_GetNumGamepadTouchpadFingerDelegate( gamepad, touchpad );
			}
		}

		internal unsafe static bool SDL_GetGamepadTouchpadFinger( nint gamepad, int touchpad, int finger, bool* down, float* x, float* y, float* pressure )
		{
			return SDL_GetGamepadTouchpadFingerDelegate( gamepad, touchpad, finger, down, x, y, pressure );
		}

		// static unsafe void EnsureExportsHaveBeenImported()
		// {
		// 	ReActionLogger.Info($"Library handle: {GetSDLLibraryHandle()}");
			
		// 	if ( NativeLibrary.TryGetExport( GetSDLLibraryHandle(), "SDL_GetNumGamepadTouchpads", out var addy ) )
		// 	{
		// 		ReActionLogger.Info($"Got da addy cuh: {addy}");
		// 	}
		// 	else
		// 	{
		// 		ReActionLogger.Info("Failed to get addy :()");
		// 	}

		// 	ReActionLogger.Info($"Library le funny symbol: {NativeLibrary.GetExport( GetSDLLibraryHandle(), "SDL_GetNumGamepadTouchpads" )}");
		// 	ReActionLogger.Info($"Library symbol: {NativeLibrary.GetExport( GetSDLLibraryHandle(), "SDL_GetNumGamepadTouchpads" )}");

		// 	if ((nint)SDL_GetNumGamepadTouchpadsDelegate == 0 )
		// 	{
		// 		SDL_GetNumGamepadTouchpadsDelegate = (delegate* unmanaged< nint, int >)NativeLibrary.GetExport( GetSDLLibraryHandle(), "SDL_GetNumGamepadTouchpads" );
		// 	}

		// 	if ((nint)SDL_GetNumGamepadTouchpadFingerDelegate == 0 )
		// 	{
		// 		SDL_GetNumGamepadTouchpadFingerDelegate = (delegate* unmanaged< nint, int, int >)NativeLibrary.GetExport( GetSDLLibraryHandle(), "SDL_GetNumGamepadTouchpadFingers" );	
		// 	}

		// 	if ((nint)SDL_GetGamepadTouchpadFingerDelegate == 0 )
		// 	{
		// 		SDL_GetGamepadTouchpadFingerDelegate = (delegate* unmanaged< nint, int, int, bool*, float*, float*, float*, bool >)NativeLibrary.GetExport( GetSDLLibraryHandle(), "SDL_GetGamepadTouchpadFinger" );
		// 	}
		// }

		static int controllerCount = 0;

		//SDL controllers all have device ids that start above 0 (with 0 being an invalid device)
		//on top of that, all device ids are unique per connection, if you plug in a controller, then unplug it, then replug it again, it'll have a different id, thus, we need some bullshit array to make it kind of nicer to work with smile
		internal static int GetControllexIndexForDeviceId( int deviceId )
		{
			if ( controllerCount == 0 )
			{
				throw new Exception( $"GetControllerIndexForDeviceId: controllerCount is 0" );
			}

			if ( extraPerControllerData.Length == 0 )
			{
				throw new Exception( $"GetControllerIndexForDeviceId: extraPerControllerData length is 0" );
			}

			for ( int i = 0; i < extraPerControllerData.Length; i++ )
			{
				if ( extraPerControllerData[i].deviceId == deviceId )
				{
					return i;
				}
			}

			//0 means a handle is invalid
#if DEBUG
			throw new Exception( $"GetControllerIndexForDeviceId: DeviceID {deviceId} was invalid" );
#else
			return 0;
#endif
		}
	}
}
