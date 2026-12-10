using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class KongPlayTests
{
    private GameObject gmObject;
    private GameManager gameManager;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        Time.timeScale = 1f;

        KongSessionData.PlayerName = "TestPlayer";
        KongSessionData.BarrelSpeed = 1f;
        KongSessionData.MinBarrelTime = 2f;
        KongSessionData.MaxBarrelTime = 4f;
        KongSessionData.StartingLives = 3;
        KongSessionData.LastScore = 0;
        KongSessionData.LastLevel = 1;
        KongSessionData.LastTime = 0f;

        gmObject = new GameObject("TestGameManager");
        gameManager = gmObject.AddComponent<GameManager>();
        gameManager.StartNewSession();

        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Time.timeScale = 1f;

        if (gmObject != null)
        {
            Object.Destroy(gmObject);
        }

        yield return null;
    }

    [UnityTest]
    public IEnumerator PauseAndResume_TogglesTimeScaleAndPausedState()
    {
        Assert.IsFalse(gameManager.IsPaused);
        Assert.AreEqual(1f, Time.timeScale, 0.001f);

        gameManager.PauseGame();
        yield return null;

        Assert.IsTrue(gameManager.IsPaused);
        Assert.AreEqual(0f, Time.timeScale, 0.001f);

        gameManager.ResumeGame();
        yield return null;

        Assert.IsFalse(gameManager.IsPaused);
        Assert.AreEqual(1f, Time.timeScale, 0.001f);
    }

    [UnityTest]
    public IEnumerator BarrelAndSpawner_ApplyConfiguredSpeedAndIntervalDefaults()
    {
        KongSessionData.BarrelSpeed = 2.5f;
        KongSessionData.MinBarrelTime = 1.5f;
        KongSessionData.MaxBarrelTime = 3.5f;

        GameObject barrelObj = new GameObject("TestBarrel");
        barrelObj.AddComponent<Rigidbody2D>();
        Barrel barrel = barrelObj.AddComponent<Barrel>();

        GameObject spawnerObj = new GameObject("TestSpawner");
        Spawner spawner = spawnerObj.AddComponent<Spawner>();

        yield return null;

        Assert.AreEqual(2.5f, barrel.speed, 0.001f);
        Assert.AreEqual(1.5f, spawner.minTime, 0.001f);
        Assert.AreEqual(3.5f, spawner.maxTime, 0.001f);

        Object.Destroy(barrelObj);
        Object.Destroy(spawnerObj);
    }

    [Test]
    public void LevelComplete_Adds1000PointsToScore()
    {
        int startScore = gameManager.score;

        gameManager.LevelComplete();

        Assert.AreEqual(startScore + 1000, gameManager.score);
    }

    [Test]
    public void LevelFailed_DecrementsLivesByOne()
    {
        int startLives = gameManager.lives;

        gameManager.LevelFailed();

        Assert.AreEqual(startLives - 1, gameManager.lives);
    }
}