# Pixel Runner

Game platformer 2D sederhana untuk Project Kelompok Game Programming. Dibuat dengan Unity 6 (URP 2D). Semua sprite pixel art digambar lewat kode, jadi tidak ada aset dari luar.

Pemain berlari dari kiri ke kanan, mengumpulkan koin, menghindari atau menginjak slime, lalu menyentuh bendera di ujung level.

## Kriteria Pengumpulan

| No | Kriteria | Implementasi | File |
|---|---|---|---|
| 1 | Animation | Animator Controller player dengan state Idle, Run, Jump, Fall. Slime dan koin punya animasi loop. Ada efek saat item diambil dan musuh diinjak | `Assets/Animations/`, `Player.cs` (`UpdateAnimator`), `Consumable.cs`, `Enemy.cs` |
| 2 | World Design | Level dengan tanah, jurang, tanjakan, one-way platform, pohon, semak, serta background 3 lapis (gunung, bukit, awan) dengan efek parallax | `GameSceneBuilder.cs` (`BuildLevel`, `BuildBackground`), `ParallaxLayer.cs` |
| 3 | Moving Character | Jalan kiri/kanan, lompat dengan gravitasi, coyote time, jump buffer, tinggi lompatan variabel, knockback, respawn saat jatuh | `Player.cs` |
| 4 | Camera Moving | Kamera mengikuti player dengan smoothing, look-ahead ke arah lari, dan dibatasi di dalam world | `CameraFollow.cs` |
| 5 | Class Inheritance | `Entity` (abstract) diturunkan ke `Player` dan `Enemy`. `Consumable` (abstract) diturunkan ke `Coin`, `HealthPotion`, `SpeedBoost` | `Entity.cs`, `Consumable.cs` dan turunannya |
| 6 | Consumable Object | 45 koin (+skor), 3 hati (+1 HP), 2 petir (lari 1.6x selama 5 detik) | `Assets/Scripts/Consumables/` |

## Class Inheritance

```mermaid
classDiagram
    MonoBehaviour <|-- Entity
    MonoBehaviour <|-- Consumable
    Entity <|-- Player
    Entity <|-- Enemy
    Consumable <|-- Coin
    Consumable <|-- HealthPotion
    Consumable <|-- SpeedBoost

    class Entity {
        <<abstract>>
        #int maxHealth
        #float moveSpeed
        +TakeDamage(int)
        +Heal(int)
        #OnDamaged()
        #Die()*
        #FaceDirection(float)
    }
    class Player {
        +TakeDamage(int, Vector2)
        +Bounce()
        +ApplySpeedBoost(float, float)
        +Freeze()
        #Die()
    }
    class Enemy {
        -float patrolDistance
        -int contactDamage
        #Die()
    }
    class Consumable {
        <<abstract>>
        #int scoreValue
        #CanBeConsumedBy(Player) bool
        #OnConsumed(Player)*
    }
    class Coin {
        #OnConsumed(Player)
    }
    class HealthPotion {
        -int healAmount
        #OnConsumed(Player)
    }
    class SpeedBoost {
        -float speedMultiplier
        -float duration
        #OnConsumed(Player)
    }
```

`Entity` menyimpan logika yang dipakai bersama (health, damage, heal, arah hadap sprite). Setiap turunan wajib mengimplementasikan `Die()` dengan caranya sendiri: player memicu Game Over, slime tergencet lalu hilang.

`Consumable` mengurus animasi melayang, deteksi sentuhan, skor, dan animasi pickup. Turunannya cukup override `OnConsumed()` untuk efek masing-masing.

## Cara Menjalankan

1. Buka folder project ini lewat Unity Hub dengan Unity **6000.3.20f1** (atau Unity 6.3 lain).
2. Buka scene `Assets/Scenes/Level1.unity`.
3. Tekan **Play**.

Kalau scene atau aset hasil generate rusak atau terhapus, buat ulang lewat menu **Tools > Platformer > Build Level Scene**.

## Kontrol

| Tombol | Aksi |
|---|---|
| A / D atau panah kiri / kanan | Jalan |
| Space / W / panah atas | Lompat (tahan untuk lompat lebih tinggi) |
| R | Restart level |

Gamepad juga didukung (stick kiri / D-pad untuk jalan, tombol bawah untuk lompat, Start untuk restart).

## Aturan Main

- Player punya 3 HP. Kena slime dari samping atau jatuh ke jurang mengurangi 1 HP.
- Injak slime dari atas untuk mengalahkannya.
- Setelah kena damage, player kebal selama 1.2 detik (sprite berkedip).
- HP habis berarti Game Over. Sentuh bendera untuk menyelesaikan level.

| Aksi | Skor |
|---|---|
| Ambil koin | 10 |
| Ambil hati / petir | 25 |
| Injak slime | 50 |
| Menyelesaikan level | 1000 + (300 - detik) x 5 |

## Struktur Project

```
Assets/
├── Animations/          Animation clip dan Animator Controller (hasil generate)
├── Art/Generated/       Sprite PNG (hasil generate)
├── Editor/
│   ├── GameSceneBuilder.cs   Generator sprite, animasi, dan scene Level1
│   ├── GameArt.cs            Gambar pixel art semua objek
│   └── PixelCanvas.cs        Helper menggambar pixel
├── Scenes/
│   └── Level1.unity     Scene utama game
└── Scripts/
    ├── Camera/          CameraFollow
    ├── Consumables/     Consumable, Coin, HealthPotion, SpeedBoost
    ├── Core/            GameManager (skor, HUD, state), InputReader
    ├── Entities/        Entity, Player, Enemy
    └── World/           ParallaxLayer, Goal
```

Data level (posisi tanah, platform, koin, musuh) ada di bagian atas `BuildScene` pada `GameSceneBuilder.cs`. Ubah angkanya lalu jalankan ulang menu **Build Level Scene** untuk mendesain ulang level.

Untuk mengganti sprite dengan gambar sendiri, timpa file PNG di `Assets/Art/Generated/` dengan nama yang sama. Perhatikan bahwa menjalankan **Build Level Scene** akan menggambar ulang PNG tersebut.

## Teknologi

- Unity 6000.3.20f1
- Universal Render Pipeline (2D Renderer)
- Input System (dengan fallback ke Input Manager lama)
- HUD memakai `OnGUI`, tanpa Canvas atau font tambahan
