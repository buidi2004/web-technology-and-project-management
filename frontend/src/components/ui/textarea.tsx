// @dthu/ui 0.2.0 · textarea
import * as React from "react"
import { cn } from "@/lib/utils"

/** Ô nhập nhiều dòng; cùng kiểu với `Input` (viền line, focus navy + vòng 3px, lỗi đỏ), co giãn theo chiều dọc. */
export function Textarea({ className, ...props }: React.ComponentProps<"textarea">) {
  return (
    <textarea
      data-slot="textarea"
      className={cn(
        "flex min-h-20 w-full resize-y coarse:text-base rounded-md border border-input bg-background px-[11px] py-[7px] text-control leading-relaxed text-foreground shadow-none transition-[color,background-color,border-color,box-shadow] duration-[120ms] outline-none placeholder:text-subtle-foreground focus-visible:border-primary focus-visible:shadow-focus-field disabled:cursor-default disabled:bg-secondary disabled:text-subtle-foreground aria-invalid:border-destructive aria-invalid:focus-visible:shadow-[0_0_0_3px_color-mix(in_srgb,var(--destructive)_25%,transparent)]",
        className,
      )}
      {...props}
    />
  )
}
