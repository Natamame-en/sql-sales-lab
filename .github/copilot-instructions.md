# Copilot への指示（sql-sales-lab）

## プロジェクト概要
- SQL/DB の学習用アプリ。ASP.NET Core（Razor Pages）＋ EF Core と Dapper の併用、PostgreSQL 16（Docker）
- テーブルは注文100万件・明細300万件の大量データ前提。あえて主キー以外のインデックスは付けていない（チューニングのビフォア／アフターを計測するため）
- 技術前提は .NET 9 / EF Core 9.0系 / Npgsql 9.0系。それ以外のバージョンのAPIは提案しない

## 回答のしかた
- 回答・説明・コード内コメントは日本語で書く
- C# の定型コード（画面の雛形、CRUDなど）は積極的に生成してよい
- SQL とチューニング対象のコードは、本人が学習のために自分で書く。完成形を丸ごと渡さず、方針・ヒント・レビューの観点を示すこと

## 設計上の約束
- 計測（SQL・実行時間・実行計画）は、各画面の「計測モードで実行」でアプリが自動記録する。計測値を手入力させるコードは書かない
- 計測結果は measurements テーブルに1回の計測で1行ずつ貯める。ビフォア／アフターを1レコードに持つ設計にしない
- region / category / status はコードマスタ化せず TEXT で直接保持する
- クエリ数の確認は EF Core の LogTo ログで行う

## Git
- コミットメッセージは Conventional Commits（feat / fix / perf / refactor / docs / test / chore）。SQLチューニングと計測の変更は perf
- main は常にデモ可能な状態に保ち、日々の作業は develop で行う
