package com.jins_jp.meme.core.data

import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Test

/**
 * [BatteryVote] の検証: 最初のパケットはすぐ出す・あとは 500 パケットごとに一番多かった残量(同数なら低い方)・
 * 区切りの途中では変わらない・切断で -1 に戻る(Windows の自己テスト --suite battery と同じ筋書き)。
 */
class BatteryVoteTest {

    private val w = BatteryVote.WINDOW

    /** count パケットを流す。battery は k 番目(0 から)の残量 */
    private fun BatteryVote.feed(count: Int, battery: (Int) -> Int) {
        repeat(count) { k -> add(battery(k)) }
    }

    @Test
    fun unknownUntilTheFirstPacketThenShownAtOnce() {
        val v = BatteryVote()
        assertEquals(-1, v.level)
        assertTrue(v.add(5))
        assertEquals(5, v.level)
    }

    @Test
    fun changesOnlyAtTheEndOfEachWindow() {
        val v = BatteryVote()
        v.feed(w) { 5 }                  // 最初の区切り(最初のパケットから数える)
        assertEquals(5, v.level)
        v.feed(w - 1) { 4 }
        assertEquals(5, v.level)         // 区切りの途中では変わらない
        assertTrue(v.add(4))
        assertEquals(4, v.level)
        v.feed(w) { 0 }
        assertEquals(0, v.level)         // 0 は充電中
    }

    @Test
    fun flickerAtABoundarySettlesToTheMajority() {
        val v = BatteryVote()
        v.feed(w) { 3 }
        v.feed(w) { k -> if (k % 3 == 2) 2 else 3 }   // 3 が多い
        assertEquals(3, v.level)
        v.feed(w - 1) { k -> if (k % 3 == 2) 3 else 2 }
        assertEquals(3, v.level)
        v.add(2)                                       // 2 が多い区切りの終わり
        assertEquals(2, v.level)
    }

    @Test
    fun aTieGoesToTheLowerLevel() {
        val v = BatteryVote()
        v.feed(w) { 4 }
        v.feed(w) { k -> if (k % 2 == 0) 4 else 3 }
        assertEquals(3, v.level)
    }

    @Test
    fun resetGoesBackToUnknownAndTheNextPacketIsShownAtOnce() {
        val v = BatteryVote()
        v.feed(w + 10) { 5 }
        v.reset()
        assertEquals(-1, v.level)
        assertTrue(v.add(1))
        assertEquals(1, v.level)
        v.feed(w - 1) { 5 }              // 数え直した区切り: 1 が 1 つ・5 が 499
        assertEquals(5, v.level)
    }

    @Test
    fun outOfRangeValuesAreIgnored() {
        val v = BatteryVote()
        assertFalse(v.add(-1))
        assertFalse(v.add(6))
        assertEquals(-1, v.level)
    }
}
