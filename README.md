<img width="869" height="500" alt="image" src="https://github.com/user-attachments/assets/e04c5c29-baa8-4b29-ad66-ae11668c9c46" />

https://youtu.be/5O-WnZhj-hI

https://github.com/coccer456-del/1151VR-HW8-414261515--

# Cloudtail — 橘貓的天空之旅

- Unity 版本：6000.6.2f1
- 遊戲類型：2D Physics 跳躍遊戲
- 程式語言：C#

## 遊戲展示

- 展示影片網址：
- GitHub 專案網址：

<!-- 在此放置遊戲展示網址 -->

## 製作流程和相關操作

### 1. 角色及遊戲場景建立

這次主要利用 AI 協助撰寫程式及建立遊戲場景。玩家角色設計成橘貓，並利用雲朵、星星及終點旗製作一個由下往上攀爬的 2D 遊戲。

場景共有 16 個雲朵平台及 15 顆可收集的星星。另外加入天空背景及飄動的裝飾雲朵，使畫面更具有層次感。

<!-- 在此放置遊戲場景截圖 -->

### 2. 角色移動及跳躍

在橘貓角色上加入 Rigidbody2D、Circle Collider 2D 及 Animator，並將 Gravity Scale 設為 3，讓角色受到重力影響。

玩家可以使用 A、D 或左右方向鍵移動角色。

```csharp
Vector2 v = body.linearVelocity;
v.x = Mathf.MoveTowards(
    v.x, axis * moveSpeed,
    acceleration * Time.fixedDeltaTime
);
body.linearVelocity = v;
```

透過 MoveTowards 逐漸改變角色的水平速度，使移動更加自然，並限制角色的水平移動範圍。

跳躍的部分則使用 AddForce。

```csharp
body.AddForce(
    Vector2.up * jumpImpulse,
    ForceMode2D.Impulse
);
```

當玩家按下 Space 且角色站在雲朵上時，便會對 Rigidbody2D 施加向上的力。透過碰撞判斷防止角色在空中無限制地跳躍。

### 3. 角色動畫及方向翻轉

使用 cat_walk1、cat_walk2、cat_walk3 三張角色圖片製作走路動畫，並透過 Animator Controller 管理 Idle、Walk 及 Airborne 三種動畫狀態。

```csharp
animator.SetBool("Walking", IsGrounded && IsMoving);
animator.SetBool("Airborne", !IsGrounded);
```

當角色向左或向右移動時，則透過修改 localScale.x 的正負值讓角色面向正確方向。

```csharp
Vector3 scale = transform.localScale;
scale.x = axis > 0 ? 1f : -1f;
transform.localScale = scale;
```

<!-- 在此放置 Animator 或角色設定截圖 -->

### 4. 雲朵平台及碰撞設定

每個雲朵平台加入 Static Rigidbody2D、Box Collider 2D 及 Platform Effector 2D。

透過 Platform Effector 2D 的單向碰撞功能，玩家可以從雲朵下方往上穿過平台，但從上方落下時可以站在雲朵上。

<!-- 在此放置雲朵 Collider 設定截圖 -->

### 5. 相機跟隨角色

利用 CameraFollow 腳本控制相機的 Y 座標。

```csharp
transform.position = new Vector3(
    0,
    Mathf.Max(minY, player.position.y + yOffset),
    -10
);
```

當玩家向上跳躍時，相機會依據角色目前的高度更新位置，讓玩家能夠持續看到上方的平台。

### 6. 星星收集及檢查點

星星使用 Trigger Collider，當角色接觸星星時，會透過 OnTriggerEnter2D 呼叫 GameDirector 更新星星數量，再將已收集的星星移除。

遊戲中另外設置 3 個檢查點，以綠色雲朵表示。玩家抵達檢查點後，系統會記錄該位置；若不小心掉落，角色會返回最近的檢查點，並增加跌落次數。

### 7. 遊戲介面及音效

GameDirector 主要負責管理遊戲狀態及 UI，畫面包含：

- Stars：目前收集的星星數量。
- Time：遊戲進行時間。
- Falls：角色跌落次數。
- Summit：登頂進度。
- 暫停、重新開始及音效開關功能。

另外加入背景音樂、跳躍與收集音效，以及粒子效果，提升遊戲的完整性。

<!-- 在此放置遊戲 UI 截圖 -->

### 8. 終點判斷及過關畫面

在最上方的平台設置一面終點旗，並在旗子上加入 Box Collider 2D，開啟 Is Trigger。

當角色碰到終點旗時，會透過 GameDirector 呼叫 SceneManager.LoadScene 切換至過關場景。

```csharp
SceneManager.LoadScene("ClearScene");
```

過關畫面會顯示收集的星星數量、完成時間及跌落次數。玩家點擊畫面任意位置，即可返回 MainScene 重新開始遊戲。

<!-- 在此放置過關畫面截圖 -->

## 遊戲操作方式

| 按鍵 | 功能 |
| --- | --- |
| A / 左方向鍵 | 向左移動 |
| D / 右方向鍵 | 向右移動 |
| Space | 跳躍 |
| Esc | 暫停或繼續遊戲 |
| R | 重新開始 |
| M | 開啟或關閉音效 |
| 滑鼠左鍵（過關畫面） | 返回遊戲場景 |

玩家需要控制橘貓沿著雲朵平台向上跳躍，沿途收集星星，最後抵達最上方的終點旗即可完成遊戲。星星為額外收集目標，不需要全部收齊才能過關。
