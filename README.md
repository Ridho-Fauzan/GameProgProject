# Pixel Runner

Game platformer 2D sederhana untuk Project Kelompok Game Programming. Dibuat dengan Unity 6 (URP 2D). Grafisnya memakai [Pixel Platformer](https://kenney.nl/assets/pixel-platformer) dari Kenney (lisensi CC0), dan level-nya disusun dengan **Tilemap**.

Pemain (astronot hijau) berlari dari kiri ke kanan, mengumpulkan koin, menghindari atau menginjak slime biru, lalu menyentuh bendera di ujung level.

## Kriteria Pengumpulan

| No | Kriteria | Implementasi | File |
|---|---|---|---|
| 1 | Animation | Animation Clip berbasis sprite + Animator Controller. Player punya state Idle, Run, Jump, Fall dengan transisi dari parameter `Speed`, `IsGrounded`, `VelocityY`. Slime, koin, dan bendera punya animasi loop. Slime berganti sprite gepeng saat diinjak | `Assets/Animations/`, `Player.cs` (`UpdateAnimator`), `Consumable.cs`, `Enemy.cs` |
| 2 | World Design | Level dari **Tilemap** dengan 3 layer di satu Grid: `Ground` (TilemapCollider2D + CompositeCollider2D), `OneWayPlatforms` (awan, PlatformEffector2D), dan `Decor` (tanpa collider). Ada jurang, tanjakan, pohon, jamur, papan arah, serta background 2 lapis (awan dan siluet pohon) dengan efek parallax | `GameSceneBuilder.cs` (`BuildLevel`, `BuildBackground`), `Assets/Tiles/`, `ParallaxLayer.cs` |
| 3 | Moving Character | Jalan kiri/kanan, lompat dengan gravitasi, coyote time, jump buffer, tinggi lompatan variabel, knockback, respawn saat jatuh | `Player.cs` |
| 4 | Camera Moving | Kamera mengikuti player dengan smoothing, look-ahead ke arah lari, dan dibatasi di dalam world | `CameraFollow.cs` |
| 5 | Class Inheritance | `Entity` (abstract) diturunkan ke `Player` dan `Enemy`. `Consumable` (abstract) diturunkan ke `Coin`, `HealthPotion`, `SpeedBoost` | `Entity.cs`, `Consumable.cs` dan turunannya |
| 6 | Consumable Object | 45 koin (+skor), 3 hati (+1 HP), 2 permata biru (lari 1.6x selama 5 detik) | `Assets/Scripts/Consumables/` |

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
2. Jalankan menu **Tools > Platformer > Build Level Scene**. Menu ini mengatur import sprite, membuat Tile dan animasi, lalu menyusun ulang `Assets/Scenes/Level1.unity`.
3. Tekan **Play**.

Langkah 2 wajib dijalankan sekali setelah pull versi baru, dan setiap kali data level di `GameSceneBuilder.cs` diubah.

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
| Ambil hati / permata | 25 |
| Injak slime | 50 |
| Menyelesaikan level | 1000 + (300 - detik) x 5 |

## Struktur Project

```
Assets/
├── Animations/          Animation clip dan Animator Controller (hasil generate)
├── Art/Kenney/          Sprite Kenney Pixel Platformer (Terrain, Decor, Items, Characters, Background)
├── Editor/
│   └── GameSceneBuilder.cs   Import sprite, Tile, animasi, dan penyusun scene Level1
├── Physics/             NoFriction (PhysicsMaterial2D)
├── Tiles/               Tile asset untuk Tilemap / Tile Palette (Terrain, Decor)
├── Scenes/
│   └── Level1.unity     Scene utama game
└── Scripts/
    ├── Camera/          CameraFollow
    ├── Consumables/     Consumable, Coin, HealthPotion, SpeedBoost
    ├── Core/            GameManager (skor, HUD, state), InputReader
    ├── Entities/        Entity, Player, Enemy
    └── World/           ParallaxLayer, Goal
```

## Mengedit Level

**Lewat kode.** Data level (`GroundSegments`, `Platforms`, `Coins`, `Enemies`, `DecorItems`) ada di `GameSceneBuilder.cs`. Satuannya cell Grid (1 tile = 1 unit). Tile tanah dipilih otomatis dari tetangganya (rumput di atas, tepi kiri/kanan, dasar), jadi cukup tentukan rentang x dan tinggi permukaan.

**Lewat Tile Palette.** Untuk menggambar tile manual:

1. Buka **Window > 2D > Tile Palette**, pilih **Create New Palette**, simpan di `Assets/Tiles/`.
2. Drag folder `Assets/Tiles/Terrain` dan `Assets/Tiles/Decor` ke jendela palette.
3. Pilih Tilemap tujuan (`Ground`, `OneWayPlatforms`, atau `Decor`) di **Active Tilemap**, lalu paint di Scene view.

Menjalankan **Build Level Scene** akan menyusun ulang `Level1.unity`, jadi hasil paint manual di scene itu akan tertimpa. Simpan desain manual sebagai scene terpisah, atau pindahkan angkanya ke data di `GameSceneBuilder.cs`. Tile asset di `Assets/Tiles/` tidak dibuat ulang, jadi scene lain yang memakainya tetap aman.

Untuk mengganti sprite, timpa PNG di `Assets/Art/Kenney/` dengan nama yang sama (ukuran tile 18 px, karakter 24 px).

## Kredit

- Grafis: [Pixel Platformer](https://kenney.nl/assets/pixel-platformer) oleh [Kenney](https://kenney.nl), lisensi CC0 (lihat `Assets/Art/Kenney/License.txt`). Background diolah dari tile background paket yang sama.

## Teknologi

- Unity 6000.3.20f1
- Universal Render Pipeline (2D Renderer)
- Input System (dengan fallback ke Input Manager lama)
- HUD memakai `OnGUI`, tanpa Canvas atau font tambahan
