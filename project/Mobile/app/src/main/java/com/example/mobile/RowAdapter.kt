package com.example.mobile

import android.view.LayoutInflater
import android.view.View
import android.view.ViewGroup
import android.widget.Button
import android.widget.TextView
import androidx.core.content.ContextCompat
import androidx.recyclerview.widget.RecyclerView

data class Row(
    val title: String,
    val subtitle: String = "",
    val meta: String = "",
    val tag: String = "",
    val tagColor: Int = 0,
    val action1: String? = null, val onAction1: (() -> Unit)? = null,
    val action2: String? = null, val onAction2: (() -> Unit)? = null
)

class RowAdapter(private var items: List<Row> = emptyList()) : RecyclerView.Adapter<RowAdapter.VH>() {

    class VH(v: View) : RecyclerView.ViewHolder(v) {
        val title: TextView = v.findViewById(R.id.tvTitle)
        val subtitle: TextView = v.findViewById(R.id.tvSubtitle)
        val meta: TextView = v.findViewById(R.id.tvMeta)
        val tag: TextView = v.findViewById(R.id.tvTag)
        val btn1: Button = v.findViewById(R.id.btnAction1)
        val btn2: Button = v.findViewById(R.id.btnAction2)
    }

    fun submit(list: List<Row>) { items = list; notifyDataSetChanged() }

    override fun onCreateViewHolder(parent: ViewGroup, viewType: Int): VH =
        VH(LayoutInflater.from(parent.context).inflate(R.layout.item_row, parent, false))

    override fun getItemCount(): Int = items.size

    override fun onBindViewHolder(h: VH, position: Int) {
        val r = items[position]

        applyBackground(h.itemView, cardBackground(r.tagColor))

        h.title.text = r.title
        h.subtitle.text = r.subtitle
        h.subtitle.visibility = if (r.subtitle.isEmpty()) View.GONE else View.VISIBLE
        h.meta.text = r.meta
        h.meta.visibility = if (r.meta.isEmpty()) View.GONE else View.VISIBLE

        if (r.tag.isEmpty()) {
            h.tag.visibility = View.GONE
        } else {
            h.tag.visibility = View.VISIBLE
            h.tag.text = r.tag
            applyBackground(h.tag, pillBackground(r.tagColor))
            if (r.tagColor != 0) {
                h.tag.setTextColor(ContextCompat.getColor(h.itemView.context, r.tagColor))
            } else {
                h.tag.setTextColor(ContextCompat.getColor(h.itemView.context, R.color.muted))
            }
        }

        bindBtn(h.btn1, r.action1, r.onAction1)
        bindBtn(h.btn2, r.action2, r.onAction2)
    }

    private fun applyBackground(v: View, drawableRes: Int) {
        val l = v.paddingLeft; val t = v.paddingTop
        val r = v.paddingRight; val b = v.paddingBottom
        v.setBackgroundResource(drawableRes)
        v.setPadding(l, t, r, b)
    }

    private fun cardBackground(tagColor: Int): Int = when (tagColor) {
        R.color.success -> R.drawable.bg_card_success
        R.color.danger -> R.drawable.bg_card_danger
        R.color.accent, R.color.primary, R.color.info -> R.drawable.bg_card_accent
        else -> R.drawable.bg_card
    }

    private fun pillBackground(tagColor: Int): Int = when (tagColor) {
        R.color.success -> R.drawable.bg_pill_success
        R.color.danger -> R.drawable.bg_pill_danger
        R.color.accent, R.color.primary, R.color.info -> R.drawable.bg_pill_info
        else -> R.drawable.bg_pill
    }

    private fun bindBtn(b: Button, text: String?, fn: (() -> Unit)?) {
        if (text == null || fn == null) {
            b.visibility = View.GONE
            b.setOnClickListener(null)
        } else {
            b.visibility = View.VISIBLE
            b.text = text
            b.setOnClickListener { fn() }
        }
    }
}
