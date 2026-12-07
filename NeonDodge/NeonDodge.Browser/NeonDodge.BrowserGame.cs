using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;
using Microsoft.Xna.Framework.Media;
using System;
using System.Collections.Generic;

namespace NeonDodge_Browser
{
	/// <summary>
	/// This is the main type for your game.
	/// </summary>
	public class NeonDodge_BrowserGame : Game
	{
		//Stores the different screens available in the game
		enum GameScreen
		{
			StartScreen,
			InstructionsScreen,
			Playing,
			GameOver
		}

		// Stores which screen is currently being displayed
		GameScreen currentScreen = GameScreen.StartScreen;
		GraphicsDeviceManager graphics;
		SpriteBatch spriteBatch;

		// Stores the keyboard state from the previous frame
		KeyboardState previousKeyboardState;

		// Stores the font used to display game text
		SpriteFont gameFont;

		//Stores the texture used to draw simple shapes
		Texture2D pixelTexture;

		//Stores the player's position and size
		Rectangle playerRectangle;

		//Stores the player's horizontal movement speed
		float playerSpeed = 400f;

		//Stores the player's horizontal position
		float playerX;

		//Stores how many lives the player has remaining
		int playerLives = 3;

		//Tracks whether the game has ended
		bool gameOver = false;

		//Tracks how long the player has survived
		float survivalTime = 0f;

		//Stores all obstacles currently in the game
		List<Rectangle> obstacles = new List<Rectangle>();

		//Controls how frequently new obstacles spawn
		float obstacleSpawnTimer = 0f;

		//Time between obstacle spawns
		float obstacleSpawnInterval = 0.5f;

		//Minimum time between obstacle spawns
		float minimumSpawnInterval = 0.25f;

		//Controls how quickly obstacle spawning increases
		float spawnIntervalDecrease = 0.01f;

		//Controls how quickly obstacles fall
		float obstacleSpeed = 400f;

		//Controls how quickly obstacle speed increases
		float obstacleSpeedIncrease = 25f;

		//Maximum obstacle falling speed
		float maximumObstacleSpeed = 1800f;

		//Random number generator for obstacle positions
		Random random = new Random();

		public NeonDodge_BrowserGame()
		{
			graphics = new GraphicsDeviceManager(this);
			Content.RootDirectory = "Content";

		}

		/// <summary>
		/// Allows the game to perform any initialization it needs to before starting to run.
		/// This is where it can query for any required services and load any non-graphic
		/// related content.  Calling base.Initialize will enumerate through any components
		/// and initialize them as well.
		/// </summary>
		protected override void Initialize()
		{
			//Position the player near the bottom-centre of the screen
			playerRectangle = new Rectangle(GraphicsDevice.Viewport.Width / 2 - 20, GraphicsDevice.Viewport.Height - 70, 40, 40);

			//Store the starting horizontal position
			playerX = playerRectangle.X;

			base.Initialize();
		}

		/// <summary>
		/// LoadContent will be called once per game and is the place to load
		/// all of your content.
		/// </summary>
		protected override void LoadContent()
		{
			// Create a new SpriteBatch, which can be used to draw textures.
			spriteBatch = new SpriteBatch(GraphicsDevice);

			// Create a 1x1 white texture that we can colour when drawing
			pixelTexture = new Texture2D(GraphicsDevice, 1, 1);

			//Load the font from the content pipeline
			gameFont = Content.Load<SpriteFont>("GameFont");

			// Set the single pixel to white
			pixelTexture.SetData(new[] { Color.White });
		}

		/// <summary>
		/// UnloadContent will be called once per game and is the place to unload
		/// game-specific content.
		/// </summary>
		protected override void UnloadContent()
		{
			// TODO: Unload any non ContentManager content here
		}

		/// <summary>
		/// Allows the game to run logic such as updating the world,
		/// checking for collisions, gathering input, and playing audio.
		/// </summary>
		/// <param name="gameTime">Provides a snapshot of timing values.</param>
		protected override void Update(GameTime gameTime)
		{
			MouseState mouseState = Mouse.GetState();
			KeyboardState keyboardState = Keyboard.GetState();
			GamePadState gamePadState = GamePad.GetState(PlayerIndex.One);

			//Detect when Enter has just been pressed
			bool enterPressed = keyboardState.IsKeyDown(Keys.Enter) && previousKeyboardState.IsKeyUp(Keys.Enter);

			//Detect when Backspace has just been pressed
			bool backspacePressed = keyboardState.IsKeyDown(Keys.Back) && previousKeyboardState.IsKeyUp(Keys.Back);

			//Store the current keyboard state for the next frame
			previousKeyboardState = keyboardState;

			//Exit the game when Escape or the gamepad Back button is pressed
			if (keyboardState.IsKeyDown(Keys.Escape) || gamePadState.Buttons.Back == ButtonState.Pressed)
			{
				try { Exit(); }
				catch (PlatformNotSupportedException) { /* ignore */ }
			}

			//Calculate how much time has passed since the previous frame
			float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;

			//Check whether the player has lost all their lives
			if (playerLives <= 0)
			{
				//Mark the game as over
				gameOver = true;
				currentScreen = GameScreen.GameOver;
			}

			//Handle the different game screens
			//Display and handle the title screen
			if (currentScreen == GameScreen.StartScreen)
			{
				//Move to the instructions screen when Enter is pressed
				if (enterPressed)
				{
					currentScreen = GameScreen.InstructionsScreen;
				}

				base.Update(gameTime);
				return;
			}

			//Display and handle the instructions screen
			if (currentScreen == GameScreen.InstructionsScreen)
			{
				//Start playing when Enter is pressed
				if (enterPressed)
				{
					currentScreen = GameScreen.Playing;
				}

				//Return to the title screen when Backspace is pressed
				if (backspacePressed)
				{
					currentScreen = GameScreen.StartScreen;
				}

				base.Update(gameTime);
				return;
			}

			//Display and handle the Game Over screen
			if (currentScreen == GameScreen.GameOver)
			{
				//Return to the title screen when Enter is pressed
				if (enterPressed)
				{
					//Reset all gameplay variables
					RestartGame();

					//Return to the title screen
					currentScreen = GameScreen.StartScreen;
				}

				base.Update(gameTime);
				return;
			}


			//Increase the survival time while the game is active
			survivalTime += deltaTime;

			//Make obstacles spawn more frequently as the player survives
			obstacleSpawnInterval = MathHelper.Max(minimumSpawnInterval, 0.8f - (survivalTime * spawnIntervalDecrease));

			//Gradually increase obstacle speed as the player survives
			obstacleSpeed = MathHelper.Min(obstacleSpeed + (obstacleSpeedIncrease * deltaTime), maximumObstacleSpeed);

			//Move the player left
			if (keyboardState.IsKeyDown(Keys.A) || keyboardState.IsKeyDown(Keys.Left))
			{
				playerX -= playerSpeed * deltaTime;
			}

			//Move the player right
			if (keyboardState.IsKeyDown(Keys.D) || keyboardState.IsKeyDown(Keys.Right))
			{
				playerX += playerSpeed * deltaTime;
			}

			//Keep the player inside the screen boundaries
			playerX = MathHelper.Clamp(playerX, 0, GraphicsDevice.Viewport.Width - playerRectangle.Width);

			//Update the player's rectangle position
			playerRectangle.X = (int)playerX;

			//Count down towards the next obstacle spawn
			obstacleSpawnTimer += deltaTime;

			if (obstacleSpawnTimer >= obstacleSpawnInterval)
			{
				//Create a new obstacle
				SpawnObstacle();

				//Reset the spawn timer
				obstacleSpawnTimer = 0f;
			}

			// Update the falling obstacles
			UpdateObstacles(deltaTime);

			//Check whether any obstacles have hit the player
			for (int i = obstacles.Count - 1; i >= 0; i--)
			{
				//Check if the current obstacle overlaps the player
				if (obstacles[i].Intersects(playerRectangle))
				{
					//Remove the obstacle that hit the player
					obstacles.RemoveAt(i);

					//Take away one life
					playerLives--;
				}
			}

			base.Update(gameTime);
		}

		/// <summary>
		/// This is called when the game should draw itself.
		/// </summary>
		/// <param name="gameTime">Provides a snapshot of timing values.</param>
		protected override void Draw(GameTime gameTime)
		{
			//Clear the screen with a black background
			GraphicsDevice.Clear(Color.Black);

			//Start drawing
			spriteBatch.Begin();

			// Display the start screen
			if (currentScreen == GameScreen.StartScreen)
			{
				//Display the game title
				string titleText = "NEON DODGE";
				Vector2 titleSize = gameFont.MeasureString(titleText);

				Vector2 titlePosition = new Vector2((GraphicsDevice.Viewport.Width - titleSize.X) / 2, GraphicsDevice.Viewport.Height / 2 - 100);

				spriteBatch.DrawString(gameFont, titleText, titlePosition, Color.Cyan);

				//Display instructions to continue
				string startText = "PRESS ENTER TO CONTINUE";
				Vector2 startSize = gameFont.MeasureString(startText);

				Vector2 startPosition = new Vector2((GraphicsDevice.Viewport.Width - startSize.X) / 2, titlePosition.Y + 100);

				spriteBatch.DrawString(gameFont, startText, startPosition, Color.White);
			}

			//Display the instructions screen
			if (currentScreen == GameScreen.InstructionsScreen)
			{
				//Display the instructions heading
				string headingText = "HOW TO PLAY";
				Vector2 headingSize = gameFont.MeasureString(headingText);

				Vector2 headingPosition = new Vector2((GraphicsDevice.Viewport.Width - headingSize.X) / 2, 100);

				spriteBatch.DrawString(gameFont, headingText, headingPosition, Color.Cyan);

				//Display the movement instructions
				string movementText = "MOVE: A / D OR LEFT / RIGHT ARROWS";
				Vector2 movementSize = gameFont.MeasureString(movementText);

				spriteBatch.DrawString(gameFont, movementText, new Vector2((GraphicsDevice.Viewport.Width - movementSize.X) / 2, 200), Color.White);

				//Display the obstacle instructions
				string avoidText = "AVOID THE FALLING OBSTACLES";
				Vector2 avoidSize = gameFont.MeasureString(avoidText);

				spriteBatch.DrawString(gameFont, avoidText, new Vector2((GraphicsDevice.Viewport.Width - avoidSize.X) / 2, 260), Color.Magenta);

				//Display the lives instructions
				string livesText = "YOU HAVE THREE LIVES";
				Vector2 livesSize = gameFont.MeasureString(livesText);

				spriteBatch.DrawString(gameFont, livesText, new Vector2((GraphicsDevice.Viewport.Width - livesSize.X) / 2, 320), Color.White);

				//Display the objective
				string objectiveText = "SURVIVE AS LONG AS POSSIBLE!";
				Vector2 objectiveSize = gameFont.MeasureString(objectiveText);

				spriteBatch.DrawString(gameFont, objectiveText, new Vector2((GraphicsDevice.Viewport.Width - objectiveSize.X) / 2, 380), Color.Cyan);

				//Display the start instruction
				string continueText = "ENTER: PLAY  |  BACKSPACE: TITLE";
				Vector2 continueSize = gameFont.MeasureString(continueText);

				spriteBatch.DrawString(gameFont, continueText, new Vector2((GraphicsDevice.Viewport.Width - continueSize.X) / 2, 480), Color.White);
			}

			// Only display gameplay elements during active gameplay
			if (currentScreen == GameScreen.Playing)
			{
				//Draw the player as a cyan rectangle
				spriteBatch.Draw(pixelTexture, playerRectangle, Color.Cyan);

				//Draw the remaining lives in the top-left corner
				for (int i = 0; i < playerLives; i++)
				{
					//Space each life indicator 30 pixels apart
					Rectangle lifeRectangle = new Rectangle(20 + (i * 30), 20, 20, 20);

					//Draw the life indicator
					spriteBatch.Draw(pixelTexture, lifeRectangle, Color.Cyan);
				}

				//Draw every obstacle in magenta
				foreach (Rectangle obstacle in obstacles)
				{
					spriteBatch.Draw(pixelTexture, obstacle, Color.Magenta);
				}

				//Display the player's current survival score
				if (!gameOver)
				{
					//Convert survival time into a whole-number score
					string scoreText = "SCORE: " + (int)survivalTime;

					//Measure the text so it can be positioned near the right edge
					Vector2 scoreSize = gameFont.MeasureString(scoreText);

					//Position the score in the top-right corner
					Vector2 scorePosition = new Vector2(GraphicsDevice.Viewport.Width - scoreSize.X - 20, 20);

					//Draw the score in cyan
					spriteBatch.DrawString(gameFont, scoreText, scorePosition, Color.Cyan);
				}
			}

			//Display the Game Over screen when all lives are lost
			if (gameOver)
			{
				//Main Game Over message
				string gameOverText = "GAME OVER";

				//Measure the text so we can centre it
				Vector2 textSize = gameFont.MeasureString(gameOverText);

				//Calculate the centred screen position
				Vector2 textPosition = new Vector2((GraphicsDevice.Viewport.Width - textSize.X) / 2, GraphicsDevice.Viewport.Height / 2 - 50);

				//Draw the Game Over message in magenta
				spriteBatch.DrawString(gameFont, gameOverText, textPosition, Color.Magenta);

				//Display the final survival score
				string finalScoreText = "FINAL SCORE: " + (int)survivalTime;

				//Measure the final score text
				Vector2 finalScoreSize = gameFont.MeasureString(finalScoreText);

				//Position it underneath the Game Over message
				Vector2 finalScorePosition = new Vector2((GraphicsDevice.Viewport.Width - finalScoreSize.X) / 2, textPosition.Y + 60);

				//Draw the final score in cyan
				spriteBatch.DrawString(gameFont, finalScoreText, finalScorePosition, Color.Cyan);

				//Display instructions for restarting the game
				string restartText = "PRESS ENTER TO RETURN TO TITLE";

				//Measure the restart message
				Vector2 restartTextSize = gameFont.MeasureString(restartText);

				//Position the message underneath the final score
				Vector2 restartTextPosition = new Vector2((GraphicsDevice.Viewport.Width - restartTextSize.X) / 2, finalScorePosition.Y + 50);

				//Draw the restart message in white
				spriteBatch.DrawString(gameFont, restartText, restartTextPosition, Color.White);
			}

			//Finish drawing
			spriteBatch.End();

			base.Draw(gameTime);
		}

		//Creates a new obstacle at a random position along the top
		private void SpawnObstacle()
		{
			//Choose a random horizontal position
			int obstacleX = random.Next(0, GraphicsDevice.Viewport.Width - 40);

			//Create a new obstacle just above the screen
			Rectangle obstacle = new Rectangle(obstacleX, -40, 40, 40);

			//Add the obstacle to the list
			obstacles.Add(obstacle);
		}

		//Updates the position of all falling obstacles
		private void UpdateObstacles(float deltaTime)
		{
			//Move each obstacle down the screen
			for (int i = 0; i < obstacles.Count; i++)
			{
				Rectangle obstacle = obstacles[i];

				//Increase the obstacle's vertical position
				obstacle.Y += (int)(obstacleSpeed * deltaTime);

				//Store the updated rectangle
				obstacles[i] = obstacle;
			}

			//Remove obstacles that have moved below the screen
			obstacles.RemoveAll(obstacle => obstacle.Y > GraphicsDevice.Viewport.Height);
		}

		//Restarts the game after the player loses all lives
		private void RestartGame()
		{
			//Restore the player to the bottom-centre of the screen
			playerRectangle.X = GraphicsDevice.Viewport.Width / 2 - 20;
			playerRectangle.Y = GraphicsDevice.Viewport.Height - 70;

			//Reset the player's horizontal position
			playerX = playerRectangle.X;

			//Restore all three lives
			playerLives = 3;

			//Reset the survival score
			survivalTime = 0f;

			//Restore the starting obstacle speed
			obstacleSpeed = 400f;

			//Restore the starting obstacle spawn interval
			obstacleSpawnInterval = 0.5f;

			//Remove all existing obstacles
			obstacles.Clear();

			//Reset the obstacle spawning timer
			obstacleSpawnTimer = 0f;

			//Restore the game to its active state
			gameOver = false;
		}
	}
}