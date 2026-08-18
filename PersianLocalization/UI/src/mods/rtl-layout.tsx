import { useEffect, useRef, useState } from "react";
import { useLocalization } from "cs2/l10n";

const STYLE_ID = "persian-localization-rtl-style";
const STORAGE_KEY = "persian-localization-rtl-enabled";
const TOOLBAR_TOGGLE_ID = "persian-localization-rtl-toolbar-toggle";
// Only present in fa-IR.json. translate() resolves through whichever locale
// dictionary is currently active, so this is null unless Persian is the
// player's active language — used to gate RTL on/off so it never leaks into
// other (LTR) languages.
const ACTIVE_LOCALE_MARKER = "PersianLocalization.RTL_ACTIVE_LOCALE_MARKER";
// Matches the "Economy" infoview icon in the bottom toolbar — used only as a
// stable anchor to find the toolbar row (`end_G0e`) and insert our own
// toggle right after it, styled with the game's own button classes so it
// blends in instead of floating as a separate overlay.
const ANCHOR_ICON_SRC_MATCH = "Economy";

// Auto-generated physical-property mirror (margin/padding/border/text-align/position/radius),
// including 4-value margin/padding shorthand handling (top right bottom left -> top left bottom right)
// and left/right cancellation (e.g. a rule with only margin-left also gets margin-right:0,
// otherwise the original stylesheet's margin-right stays active alongside it),
// extracted from the game's own compiled UI stylesheet, plus a small number of
// manually verified flex-direction overrides and exclusions for specific components
// (see EXCLUDE_CLASS_SUBSTRINGS in the generator script for the reasoning behind each).
// The game's CSS engine (COHTML / Coherent Renoir) does not support the
// "direction" CSS property, so layout must be mirrored by swapping the
// physical left/right properties directly instead of relying on direction: rtl.
//
// Bare HTML-tag selectors (e.g. a global "p{text-align:left}" reset) are
// deliberately left untouched: COHTML's cascade appears to let later
// source-order rules win even over higher-specificity ones, so mirroring
// a low-specificity tag selector here would incorrectly override
// intentionally-centered higher-specificity rules (e.g. dialog messages).
//
// Deliberately NOT using !important: this stylesheet is appended to <head>
// after the game's own stylesheet, so equal-specificity rules already resolve
// in our favor via cascade order.
const RTL_CSS = `
.balloon_H23.up_ehW.start_wu1,.balloon_H23.down_ztr.start_wu1{padding-right:var(--arrowSize);padding-left:0}
.balloon_H23.up_ehW.center_hug,.balloon_H23.down_ztr.center_hug{padding-right:calc(.5*var(--arrowSize));padding-left:calc(.5*var(--arrowSize))}
.balloon_H23.up_ehW.end_EKq,.balloon_H23.down_ztr.end_EKq{padding-left:var(--arrowSize);padding-right:0}
.balloon_H23.left_LHd{padding-left:var(--arrowSize);padding-right:0}
.balloon_H23.right_JdH{padding-right:var(--arrowSize);padding-left:0}
.left_LHd .arrow_Xfn{right:var(--arrowSize);left:auto}
.right_JdH .arrow_Xfn{left:var(--arrowSize);right:auto}
.legend_efO{flex-grow: 1;flex-shrink: 1;flex-basis: auto;display: flex;flex-direction: row-reverse;align-items: center;justify-content: space-between;font-size:  var(--fontSizeS) ;color:  var(--textColorDim)}   
.construction-cost-field_I8G{justify-content:flex-end!important;flex-direction:row-reverse}
.anchored-balloon_AYp.left_SI8{right:calc(var(--posX) - var(--gap));left:auto}
.anchored-balloon_AYp.right_RQp{right:calc(var(--posX) + var(--gap));left:auto}
.panel-backdrop_HbC{right:0;left:0}
.pointer-barrier_etG{right:0;left:0}
.input-stack-debug-display_lFP{left:0;right:auto}
.button_d0d{border-right-width:var(--stroke2);border-left-width:var(--stroke2);border-right-color:#dcdcdc;border-left-color:#888}
.hint_GfT{margin:-0.8335em 0 -0.8335em 6rem}
.image_EBv{right:0;left:auto}
.content_gqa{padding-right:var(--contentPaddingHorizontal);padding-left:var(--contentPaddingHorizontal)}
.scrollable_DXr.track-reserve-x_KAJ .content_gqa{padding-left:var(--scrollbarPadding);padding-right:0}
.scrollable_DXr.track-visible-y_RCA .content_gqa{padding-left:var(--scrollbarPadding);padding-right:0}
.track_e3O.x_TNK{right:var(--scrollbarMarginHorizontal);left:var(--scrollbarMarginHorizontal)}
.scrollable_DXr.track-visible-y_RCA .track_e3O.x_TNK{left:var(--scrollbarSize);right:auto}
.track_e3O.y_SMM{left:calc((var(--scrollbarSize) - var(--scrollbarThumbSize))/2);right:auto}
.track-new_q_4{border-right-width:var(--stroke3);border-left-width:var(--stroke3);border-right-color:var(--commonBlack);border-left-color:var(--commonBlack)}
.thumb_Cib{right:0;left:auto}
.thumb_Cib:after{right:-7rem;left:-7rem}
.hint-item__j0+.hint-item__j0{margin-right:10rem;margin-left:0}
.hint_dM0{margin:0 0 0 4rem}
.button_ehL{padding:4rem 8rem 4rem 8rem;border-right-width:var(--stroke2);border-left-width:var(--stroke2)}
[id^=tooltip] .button_ehL{padding:1rem 4rem 1rem 4rem;margin-left:2rem;margin-right:0;border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.left-tab_Hvf{margin-left:10rem;margin-right:0}
.right-tab_QsA{margin-right:10rem;margin-left:0}
.label_qmW{border-right-width:var(--stroke2);border-left-width:var(--stroke2);border-right-color:var(--keyboardHintColor);border-left-color:var(--keyboardHintColor);padding:0 4rem 0 4rem;margin:0 2rem!important 0 2rem}
.hint_gBC{margin-left:6rem;margin-right:0}
.toggle_cca{padding-left:var(--gap1);padding-right:var(--gap1);border-right-width:var(--stroke2);border-left-width:var(--stroke2);border-right-color:var(--accentColorLight);border-left-color:var(--accentColorLight)}
.toggle_cca.undefined{padding-left:var(--gap3);padding-right:var(--gap3)}
.checkbox_Y9N{margin-left:.6em;margin-right:0;padding-left:var(--gap1);padding-right:var(--gap1);border-right-width:var(--stroke2);border-left-width:var(--stroke2);border-right-color:var(--textColorDarkDimmer);border-left-color:var(--textColorDarkDimmer)}
.checkbox_Y9N.checked{border-right-color:var(--completedColor);border-left-color:var(--completedColor)}
.checkbox-ifs_dGH{margin-left:.6em;margin-right:0;padding-left:var(--gap1);padding-right:var(--gap1);border-right-width:var(--stroke3);border-left-width:var(--stroke3);border-right-color:var(--ifsCheckboxColor);border-left-color:var(--ifsCheckboxColor)}
.checkbox-ifs_dGH.checked{border-right-color:var(--ifsCheckboxColor);border-left-color:var(--ifsCheckboxColor)}
.icon-column_K_S{margin-right:16rem;margin-left:0}
.triggers_Da1{padding-right:64rem;padding-left:0}
.bottom-columns_v_3{padding-left:24rem;padding-right:24rem}
.balloon-columns_T56{padding-right:80rem;padding-left:0}
.hints_jKY{margin:16rem 0 0 0}
.hints_jKY .pages_kqp{right:50%;left:auto}
.hints_jKY .hint_Elc button [class^=label]{text-align:right}
.pages_kqp+.hints-next_E81{margin-right:4rem;margin-left:0}
.pages_kqp+.hints-prev_YHO+.pages_kqp{margin-left:4rem;margin-right:0}
.hints-next_E81 [class^=action-guide]>button [class^=label]{text-align:left;margin-left:-2em;margin-right:0}
.hints-prev_YHO [class^=action-guide]>button [class^=label]{margin-right:-2em;margin-left:0}
.floating-hint_Yt1{right:50%;left:auto}
.floating-hint-top-right_Vvx{right:100%;left:auto;margin:-8rem 16rem 0 0}
.tutorial-layout_pDs{border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius);border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.left-rounded_lBV{border-top-right-radius:var(--action-button-border-radius);border-bottom-right-radius:var(--action-button-border-radius)}
.right-rounded_jfG{border-top-left-radius:var(--action-button-border-radius);border-bottom-left-radius:var(--action-button-border-radius)}
.container_RSa:before{right:0;left:0}
.item_p05{padding:4rem 8rem 4rem 8rem}
.button-text_U4q{padding:4rem 8rem 4rem 8rem;border-right-width:var(--stroke2);border-left-width:var(--stroke2)}
.label_MOA{margin-right:.3em;margin-left:0}
.floating-input-hint_cCf{border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius);border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.panel_YqS{border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius);border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.content_AD7{padding-right:var(--contentPaddingHorizontal);padding-left:var(--contentPaddingHorizontal)}
.header_Bpo:first-child,.content_AD7:first-child,.footer_pD5:first-child{border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius)}
.header_Bpo:last-child,.content_AD7:last-child,.footer_pD5:last-child{border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.icon_OVK{margin-left:10rem;margin-right:0}
.close-button_wKK{margin-right:10rem;margin-left:0}
.toggle_Q44{margin-right:10rem;margin-left:0}
.floating-hint_s8E{right:50%;left:auto}
.pdx-button-row_Dor button+button{margin-right:8rem;margin-left:0}
.error-message_r4_{text-align:right}
.buttons_lZi .button_gJo [class*=hint]{left:0px;right:auto}
.buttons_lZi .button_gJo+.button_gJo{margin-right:10rem;margin-left:0}
.footer-label_AHF{margin-right:10rem;margin-left:0}
.icon_JQd{margin-left:16rem;margin-right:0}
.error-details_RaN .copy-button_V8I{left:16rem;right:auto}
.scroll-hint_qfE{margin:0 6rem 6rem 6rem;padding:6rem 6rem 6rem 6rem}
.scroll-hint_qfE .scroll-hint-label_ZAM{margin-right:6rem;margin-left:0}
.hint_oLL{left:34rem;right:auto;margin-right:6rem;margin-left:0}
.error-count_iyv{margin-right:12rem;margin-left:0;padding:0 6rem 0 8rem}
.button_HeP{border-right-width:var(--stroke2);border-left-width:var(--stroke2);border-right-color:var(--buttonStrokeGreen);border-left-color:var(--buttonStrokeGreen)}
.button_HeP:hover,.button_HeP:hover.focused,.button_HeP:hover.selected{border-right-width:var(--stroke2);border-left-width:var(--stroke2);border-right-color:var(--buttonStrokeLightGreen);border-left-color:var(--buttonStrokeLightGreen)}
.button_HeP:active,.button_HeP:active.focused,.button_HeP:active.selected{border-right-width:var(--stroke2);border-left-width:var(--stroke2);border-right-color:var(--buttonStrokeLightGreen);border-left-color:var(--buttonStrokeLightGreen)}
.button_HeP.focused{border-right-width:var(--stroke2);border-left-width:var(--stroke2);border-right-color:var(--buttonStrokeLightGreen);border-left-color:var(--buttonStrokeLightGreen)}
.button_HeP.selected{border-right-width:var(--stroke2);border-left-width:var(--stroke2);border-right-color:var(--buttonStrokeLightGreen);border-left-color:var(--buttonStrokeLightGreen)}
.button_HeP.negative_ocn{border-right-width:var(--stroke2);border-left-width:var(--stroke2);border-right-color:var(--buttonStrokeRed);border-left-color:var(--buttonStrokeRed)}
.button_HeP.negative_ocn:hover,.button_HeP.negative_ocn:hover.focused,.button_HeP.negative_ocn:hover.selected{border-right-width:var(--stroke2);border-left-width:var(--stroke2);border-right-color:var(--buttonStrokeLightRed);border-left-color:var(--buttonStrokeLightRed)}
.button_HeP.negative_ocn:active,.button_HeP.negative_ocn:active.focused,.button_HeP.negative_ocn:active.selected{border-right-width:var(--stroke2);border-left-width:var(--stroke2);border-right-color:var(--buttonStrokeLightRed);border-left-color:var(--buttonStrokeLightRed)}
.button_Ylt{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.button_Yp5{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.hint_DYv{margin-left:4rem;margin-right:0}
.paradox-dialog_wt7{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.content_hZD{padding:0 20rem 10rem 20rem}
.button-row_tSi button+button{margin-right:8rem;margin-left:0}
.light-field_CGM{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.dark-field_bE7{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.form-field_D62{border-right-width:var(--stroke2);border-left-width:var(--stroke2)}
.form-field-input_Qxc{border-right-width:var(--stroke2);border-left-width:var(--stroke2)}
.forgot-password-link_Wch{border-right-width:var(--stroke2);border-left-width:var(--stroke2);margin-right:1rem;margin-left:0}
.month-field_Um1{margin-left:4rem;margin-right:0}
.year-field_l7n{margin-left:4rem;margin-right:0}
.toggle_Zwc{border-right-width:var(--stroke1);border-left-width:var(--stroke1);margin-left:10rem;margin-right:0}
.primary-button_klN{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.registration-hint_iqm{margin-left:4rem;margin-right:0}
.label_Ujn{margin-right:4rem;margin-left:0}
.document-scrollable_EHj{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.document-scrollable_EHj.focused{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.document-text_T4G p{text-align:right}
.scroll-hint_vKd .scroll-hint-label_qUP{margin-right:6rem;margin-left:0}
.hint_PBH{margin:0 12rem 0 -6rem}
.hint_PBH.dropdown-item-hint_Q7U{margin:0 6rem 0 0}
.hint_PBH.checkbox-hint_b3B{margin:0 -1.7rem 0 6rem}
.button_ke4{padding-left:var(--gap2);padding-right:var(--gap2);border-top-right-radius:var(--floatingToggleBorderRadius);border-top-left-radius:var(--floatingToggleBorderRadius);border-bottom-right-radius:var(--floatingToggleBorderRadius);border-bottom-left-radius:var(--floatingToggleBorderRadius)}
.button_7tF{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.hint_zER{margin-left:8rem;margin-right:0}
.button_uFa{border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius);border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.button_uFa:hover,.button_uFa.focused{padding-right:32rem;padding-left:0}
.button_uFa:active{padding-right:32rem;padding-left:0}
.button_uFa[disabled],.button_uFa[disabled]:hover,.button_uFa[disabled]:active{padding-right:20rem;padding-left:0}
.icon_zVk{margin-left:20rem;margin-right:0}
.label_NLv{text-align:right;justify-content:space-between;flex-direction:row-reverse}
.dropdown-toggle_bN9{padding-right:8rem;padding-left:8rem;border-right-width:var(--stroke2);border-left-width:var(--stroke2);border-right-color:#dcdcdc;border-left-color:#888;text-align:right;justify-content:flex-end}
.indicator_lzV{margin-right:8rem;margin-left:0}
.dropdown-menu_rL4{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.dropdown-item_t3P{text-align:right}
.content_Cdk{border-top-right-radius:var(--panelRadiusInnerSIP);border-top-left-radius:var(--panelRadiusInnerSIP);border-bottom-right-radius:var(--panelRadiusInnerSIP);border-bottom-left-radius:var(--panelRadiusInnerSIP)}
.header_8H_{padding-right:var(--foldoutPaddingHorizontal);padding-left:var(--foldoutPaddingHorizontal)}
.foldout-expanded .foldout-item_wOF .header_8H_{padding-right:calc(var(--foldoutPaddingHorizontal)*2*var(--nesting));padding-left:0}
.toggle_yQv{margin-right:2rem;margin-left:0}
.header_o7z{border-top-right-radius:var(--panelRadiusInnerSIP);border-top-left-radius:var(--panelRadiusInnerSIP);border-bottom-right-radius:var(--panelRadiusInnerSIP);border-bottom-left-radius:var(--panelRadiusInnerSIP)}
.toggle_r8A{margin-left:6rem;margin-right:0}
.info-row_QQ9{border-top-right-radius:var(--panelRadiusInnerSIP);border-top-left-radius:var(--panelRadiusInnerSIP);border-bottom-right-radius:var(--panelRadiusInnerSIP);border-bottom-left-radius:var(--panelRadiusInnerSIP);flex-direction:row-reverse}
.left_RyE{text-align:right;justify-content:flex-end}
.right_ZUb{text-align:left;justify-content:flex-start;flex-grow:0}
.right_ZUb.link_ICj{border-top-right-radius:var(--panelRadiusInnerSIP);border-top-left-radius:var(--panelRadiusInnerSIP);border-bottom-right-radius:var(--panelRadiusInnerSIP);border-bottom-left-radius:var(--panelRadiusInnerSIP)}
.app-container_Y5l{right:0;left:0}
.hint_oU0{margin:-0.8335em 0 -0.8335em 6rem}
.hint_oU0:last-child{margin-right:4rem;margin-left:0}
.slider_g0V{border-top-right-radius:calc(.5*var(--trackSize));border-top-left-radius:calc(.5*var(--trackSize));border-bottom-right-radius:calc(.5*var(--trackSize));border-bottom-left-radius:calc(.5*var(--trackSize))}
.range_K3G{border-top-right-radius:calc(.5*var(--trackSize));border-top-left-radius:calc(.5*var(--trackSize));border-bottom-right-radius:calc(.5*var(--trackSize));border-bottom-left-radius:calc(.5*var(--trackSize))}
.slider-wrapper_uhm{right:60rem;left:auto}
.gamepad .slider-wrapper_uhm{right:190rem;left:auto}
.slider-wrapper_uhm>div:after{right:50%;left:auto;margin-right:-2px;margin-left:0}
.button_WPv{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.button_WPv.selected{border-right-color:var(--accentColorLight);border-left-color:var(--accentColorLight)}
.hint_EbX{right:0;left:auto}
.children_ab1{padding:0 8rem 8rem 2rem}
.toggle_wf6.toggle_wf6{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.input_Wfi,.picker-toggle_d6k,.dropdown-toggle_kaj{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.input_Wfi:active,.input_Wfi:focus,.input_Wfi.active,.picker-toggle_d6k:active,.picker-toggle_d6k:focus,.picker-toggle_d6k.active,.dropdown-toggle_kaj:active,.dropdown-toggle_kaj:focus,.dropdown-toggle_kaj.active{border-right-color:var(--accentColorLight);border-left-color:var(--accentColorLight)}
.secondary-picker-toggle_lHu{margin-right:6rem;margin-left:0}
[class^=menu-ui] .picker-toggle_d6k.focused{border-right-color:var(--menuControlBorder);border-left-color:var(--menuControlBorder)}
.vector-label_fxy{padding:3rem 3rem 3rem 6rem}
.vector-input_B11+.vector-label_fxy{padding-right:5rem;padding-left:0}
.slider-container_Q_K{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.slider-input_DXM{margin-right:5rem;margin-left:0}
.picker_Ij2{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.picker-popup_pUb{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.swatch_wOH{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.group-children_Zwx .editor-item_VnW{padding:5rem 8rem 5rem 5rem}
.expandable-header_hQZ{padding:4rem 4rem 4rem 8rem;border-right-width:var(--stroke1);border-left-width:var(--stroke1);text-align:right}
.header-label_H79{margin-right:4rem;margin-left:0}
.label-right__bo{text-align:left}
.gradient-slider_iFK{margin-right:34rem;margin-left:0}
.ranged-slider_zaP{margin-right:34rem;margin-left:0}
.icon_D21{margin-right:10rem;margin-left:0}
.sub-item_nMN{margin-right:18rem;margin-left:0}
.container_uJ9{margin-right:10rem;margin-left:0}
.label-container_e_F{margin-right:6rem;margin-left:0}
.editor-button-row_NuZ .button_dLA+.button_dLA{margin-right:6rem;margin-left:0}
.dropdown-flag-item_EcT{text-align:right}
.toggle_RyX{margin-left:12rem;margin-right:0}
.dropdown-toggle_Iei{text-align:right}
.indicator_Not{margin-right:4rem;margin-left:0}
.dropdown-menu_cSm{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.dropdown-item_Hjk{text-align:right;justify-content:flex-end}
.dropdown-item_Hjk.selected{border-right-color:var(--accentColorLight);border-left-color:var(--accentColorLight)}
.dropdown-item_Hjk.selected:hover{border-right-color:var(--accentColorLight);border-left-color:var(--accentColorLight)}
.dropdown-item_Hjk.selected:active{border-right-color:var(--accentColorLight);border-left-color:var(--accentColorLight)}
.toggle-flags-button_T7X{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.toggle-flags-button_T7X.selected{border-right-color:var(--accentColorLight);border-left-color:var(--accentColorLight)}
.toggle-flags-button_T7X.selected:hover{border-right-color:var(--accentColorLight);border-left-color:var(--accentColorLight)}
.toggle-flags-button_T7X.selected:active{border-right-color:var(--accentColorLight);border-left-color:var(--accentColorLight)}
.dropdown-flag-item_uJx{text-align:right}
.dropdown-flag-item_uJx.checked{border-right-color:var(--accentColorLight);border-left-color:var(--accentColorLight)}
.dropdown-flag-item_uJx.checked:hover{border-right-color:var(--accentColorLight);border-left-color:var(--accentColorLight)}
.dropdown-flag-item_uJx.checked:active{border-right-color:var(--accentColorLight);border-left-color:var(--accentColorLight)}
.toggle_qtt{margin-left:6rem;margin-right:0}
.icon_LQ9{margin-left:4rem;margin-right:0}
.hint_Rzc{right:0;left:auto}
.label_FW0{margin-left:4rem;margin-right:0}
.button_N5R{margin-right:4rem;margin-left:0}
.hint_Izr{right:0;left:auto}
.action_Qc6{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.needle_PzX{right:12rem;left:auto}
.editor_Es7{border-right-width:var(--stroke1);border-left-width:var(--stroke1);border-right-color:var(--animation-curve-editor-border-color);border-left-color:var(--animation-curve-editor-border-color);border-top-right-radius:var(--animation-curve-editor-border-radius);border-top-left-radius:var(--animation-curve-editor-border-radius);border-bottom-right-radius:var(--animation-curve-editor-border-radius);border-bottom-left-radius:var(--animation-curve-editor-border-radius)}
.tooltip-label_JO7{margin-left:10rem;margin-right:0}
.slider_KXG{border-top-right-radius:calc(.5*var(--trackSize));border-top-left-radius:calc(.5*var(--trackSize));border-bottom-right-radius:calc(.5*var(--trackSize));border-bottom-left-radius:calc(.5*var(--trackSize))}
.range_nHO{border-top-right-radius:calc(.5*var(--trackSize));border-top-left-radius:calc(.5*var(--trackSize));border-bottom-right-radius:calc(.5*var(--trackSize));border-bottom-left-radius:calc(.5*var(--trackSize))}
.svg-wrapper_Yor svg{left:0;right:0}
.legend-item_VZt{margin-right:8rem;margin-left:0}
.legend-color_IWP{margin-left:4rem;margin-right:0}
.color-legend_Bzi{flex-direction:row-reverse}
.symbol_aAH{margin-left:.5em;margin-right:0}
.label_kfd{margin-left:.4em;margin-right:0}
.value_rfe{margin-right:.4em;margin-left:0}
.thumb_z1a{border-right-width:var(--stroke2);border-left-width:var(--stroke2)}
.label_GH4{margin-left:5rem;margin-right:0}
.input_zfe{margin-right:5rem;margin-left:0;border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.thumb_ydk{border-right-width:var(--stroke2);border-left-width:var(--stroke2)}
.thumb_l7W{right:0;left:auto;border-right-width:var(--stroke2);border-left-width:var(--stroke2)}
.sv_Nf5{right:0;left:auto}
.hex-input_hFc{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.list-item_eZG{margin-right:calc(16rem*var(--level));margin-left:0}
.list-item_eZG .name_Mx8{text-align:right}
.placeholder-margin_S8d{margin-right:20rem;margin-left:0}
.label_dKE{margin-left:10rem;margin-right:10%}
.image-container_jpQ{margin-left:10%;margin-right:10rem}
.theme-icon_OYQ{border-top-right-radius:calc((var(--size) - 2rem)/8 + 1rem);border-top-left-radius:calc((var(--size) - 2rem)/8 + 1rem);border-bottom-right-radius:calc((var(--size) - 2rem)/8 + 1rem);border-bottom-left-radius:calc((var(--size) - 2rem)/8 + 1rem)}
.label_qsp{right:0;left:auto}
.hint_aHi{margin-left:6rem;margin-right:0}
.input_sYI,.label_FEo{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.input_sYI:focus{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.container_Hgg.focused .label_FEo,.container_Hgg:hover .label_FEo{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.sort-label_KDJ{margin-left:12rem;margin-right:0}
.sort-button_UDY{border-left-width:var(--stroke2);border-left-color:var(--menuBorderColor2);border-right-width:0}
.sort-button_UDY:first-child{border-top-right-radius:4rem;border-bottom-right-radius:4rem}
.sort-button_UDY:last-child{border-top-left-radius:4rem;border-bottom-left-radius:4rem;border-left-width:0}
.sort-button_UDY+.sort-button_UDY{border-left-width:0}
.container_W62{border-right-width:var(--stroke2);border-left-width:var(--stroke2);border-right-color:var(--menuBorderColor2);border-left-color:var(--menuBorderColor2)}
.input_AhI{border-right-width:var(--stroke2);border-left-width:var(--stroke2);border-right-color:var(--menuBorderColor2);border-left-color:var(--menuBorderColor2)}
.sub-screen__iU{right:0;left:0}
.header-title_Lr3{margin-left:12rem;margin-right:0}
.header-button_Hid{border-right-width:var(--stroke2);border-left-width:var(--stroke2)}
.back-button_sEa{margin-left:12rem;margin-right:0;padding-left:4rem;padding-right:0}
.detail-section_aIw{border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius);border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.title_eSB{margin:21rem 24rem 21rem 24rem}
.field_rvA{flex-direction:row-reverse}
.field_rvA .label_Sfx{margin:4rem 0 4rem 12rem;text-align:right}
.field_rvA .value_TJa{justify-content:flex-start}
.field_rvA .ellipsis_MBL{text-align:left}
.field_rvA .multiline_Db9{text-align:left}
.theme-icon_mTh{margin-left:8rem;margin-right:0}
.humidity-icon_jtJ{margin-left:6rem;margin-right:0}
.footer-button_d4A+.footer-button_d4A{margin-right:12rem;margin-left:0}
.overlay_oTY{left:0;right:auto}
.container_vNp{border-right-width:var(--stroke2);border-left-width:var(--stroke2);border-right-color:var(--menuBorderColor2Inverted);border-left-color:var(--menuBorderColor2Inverted)}
.prerequesite_wAf .name_fwE{text-align:right}
.scroll-hint_Ct1{margin:-0.5em 6rem 6rem 6rem;padding:6rem 6rem 6rem 6rem}
.scroll-hint_Ct1 .scroll-hint-label_hfN{margin-right:6rem;margin-left:0}
.dlc-icon_lxd{margin:.1em .1em .1em 0}
.subscribe-row_i6e sub{margin-right:.5em;margin-left:0}
.progress-row_g5_{text-align:right}
.save-slot-item_oai{padding:0 36rem 0 12rem;text-align:right;justify-content:flex-end}
.theme-icon_tB3{margin-left:10rem;margin-right:0}
.state-icon_zkF{margin-left:10rem;margin-right:0}
.population-value_XhI{margin-right:24rem;margin-left:0}
.population-icon_aqa{margin-right:6rem;margin-left:0}
.date_Oac{margin-right:16rem;margin-left:0;text-align:left}
.hint_iLn{margin:0 0rem 0 6rem}
.warning-icon_mE2{margin-left:6rem;margin-right:-32rem}
.save-slot-list_MCn{border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius);border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.name-field__Sm{padding:16rem 0 24rem 0}
.detail_LOs{margin-right:12rem;margin-left:0}
.save-list_zHX{border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius);border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.name-field_FGr{padding:16rem 0 24rem 0}
.item_OsC{padding:8rem 36rem 8rem 12rem;text-align:right;justify-content:flex-end}
.theme-icon_yUd{margin-left:10rem;margin-right:0}
.warning-icon_c5o{margin-left:6rem;margin-right:-32rem}
.state-icon_YfD{margin-left:10rem;margin-right:0}
.population-value_yQT{margin-right:24rem;margin-left:0}
.population-icon_PF9{margin-right:6rem;margin-left:0}
.date_OyK{margin-right:16rem;margin-left:0;text-align:left}
.hint_s2u{margin:0 0 0 6rem}
.item-new_owe{padding-right:38rem;padding-left:0}
.item-new_owe .title_qyE{padding-right:10rem;padding-left:0}
.gamepad .item-new_owe.focused,.gamepad .item-new_owe.item-new-selected_XrB{padding-right:36rem;padding-left:0}
.gamepad .item-new_owe.focused .title_qyE,.gamepad .item-new_owe.item-new-selected_XrB .title_qyE{padding-right:4rem;padding-left:0}
.item-container_NoI .favorite-icon_bgV{margin-left:6rem;margin-right:6rem}
.item-container_NoI .grid-mode_bUv{left:5%;right:auto}
.grid-row_Uxw .item-container_NoI:hover:after{right:0;left:auto}
.list-item_qRg .image_scT{margin-left:6rem;margin-right:0}
.list-item_qRg .badge_H2J{margin-left:6rem;margin-right:0}
.list-item_qRg .name_u39{text-align:right}
.list-item_qRg .dir-arrow_DVY{margin-right:6rem;margin-left:0}
.grid-item_qEa .image_scT{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.grid-item_qEa .badge_H2J{left:5%;right:auto}
.grid-item_qEa .badge-padding_KbI{padding-left:25%;padding-right:0}
.grid-item_qEa.selected .image_scT{border-right-color:var(--accentColorNormal);border-left-color:var(--accentColorNormal)}
.grid-item_qEa .name_u39{right:3rem;left:1px;text-align:right}
.grid-item_qEa .dir-arrow_DVY{left:0;right:auto}
.hint_zzq{right:0;left:auto}
.control_p7u+.control_p7u{margin-right:4rem;margin-left:0}
.label_Mi4{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.toggle_IOi,.action_AoQ{border-right-width:var(--stroke1);border-left-width:var(--stroke1);text-align:right}
.toggle-label_UK9{margin-right:6rem;margin-left:0}
.dropdown-toggle_ODx{text-align:right}
.dropdown-toggle_ODx.focused{border-right-color:var(--focusedColor);border-left-color:var(--focusedColor)}
.indicator_JII{margin-right:8rem;margin-left:0}
.dropdown-menu_xq2{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.dropdown-item_R_l{text-align:right}
.style--bright-blue .dropdown-toggle_ODx.focused{border-right-color:var(--focusedColor);border-left-color:var(--focusedColor)}
.style--bright-blue .dropdown-menu_xq2{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.dropdown-flag-item_vBc{text-align:right}
.dropdown-flag-item_vBc.focused .toggle_oG_{border-right-color:var(--focusedColor);border-left-color:var(--focusedColor)}
.item_yJO.pill_rPg+.item_yJO.pill_rPg{margin-right:6rem;margin-left:0}
.thumb_LJh+.thumb_LJh{margin-right:6rem;margin-left:0}
.label_j_K{margin-right:6rem;margin-left:0}
.hint_hzP{margin-left:6rem;margin-right:0}
.multi-unit_b00{margin-right:6rem;margin-left:0}
.multi-unit_b00.tooltip-icon_OAh{margin:0 0 0 6rem}
.right_wuq{margin-right:8rem;margin-left:0}
.right_wuq .delete-button_iT6{margin-right:8rem;margin-left:0}
.multiline-text_INX>:nth-child(2){margin-right:1em;margin-left:0}
.help-box_fXH{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.back-button_rnO{margin-left:8rem;margin-right:0}
.back-button_rnO+.title_zOE{padding-left:34rem;padding-right:0}
.page_hHC{right:calc(var(--offset)*100%);left:auto}
.input_UVn{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.actions_qt8{padding:4rem 0 4rem 4rem}
.popup_OTO{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.value_Mug{margin-right:-1px;margin-left:0;text-align:right}
.toggle_GUy{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.editor-section_zoX .editor-section_zoX{margin-right:4rem;margin-left:0}
.header_MLk{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.toggle_XlP,.action_T_m{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.toggle_XlP{padding:4rem 4rem 4rem 8rem}
.toggle_XlP .label_OqN{margin-right:4rem;margin-left:0;text-align:right}
.content_yUv{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.dropdown-toggle_th2{border-right-width:var(--stroke2);border-left-width:var(--stroke2);text-align:right}
.indicator_Iwz{margin-right:8rem;margin-left:0}
.dropdown-menu_uEW{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.dropdown-item_IIB{text-align:right}
.loading-overlay_ica{right:0;left:0}
.conflict-title_uNI{margin:0 0!important 0 6rem}
.secondary-progress_Zpo{left:0;right:auto}
.label_nBK{right:0;left:0}
.progress-bar_d6t{border-top-right-radius:calc(.5*var(--trackSize));border-top-left-radius:calc(.5*var(--trackSize));border-bottom-right-radius:calc(.5*var(--trackSize));border-bottom-left-radius:calc(.5*var(--trackSize))}
.progress_egi{border-top-right-radius:calc(.5*var(--trackSize));border-top-left-radius:calc(.5*var(--trackSize));border-bottom-right-radius:calc(.5*var(--trackSize));border-bottom-left-radius:calc(.5*var(--trackSize))}
.progress-bar_opz{border-right-width:var(--stroke2);border-left-width:var(--stroke2);border-top-right-radius:calc(.5*var(--trackSize));border-top-left-radius:calc(.5*var(--trackSize));border-bottom-right-radius:calc(.5*var(--trackSize));border-bottom-left-radius:calc(.5*var(--trackSize))}
.progress-bar_opz.focused{border-right-color:var(--focusedColor);border-left-color:var(--focusedColor)}
.progress_LzM{border-top-right-radius:calc(.5*var(--trackSize) - 2rem);border-top-left-radius:calc(.5*var(--trackSize) - 2rem);border-bottom-right-radius:calc(.5*var(--trackSize) - 2rem);border-bottom-left-radius:calc(.5*var(--trackSize) - 2rem)}
.progress_LzM:after{right:0;left:auto}
.label_Xu6{right:0;left:0}
.progress-label_SHk{right:0;left:0}
.overlay-action_CD_+.overlay-action_CD_{margin-right:50rem;margin-left:0}
.icon_Cu3{margin-left:10rem;margin-right:0}
.logo-screen_KLI{right:0;left:0}
.logo-screen_KLI:after{right:0;left:0}
.backdrop__Hj{right:0;left:0}
.splash-screen_vso{right:0;left:0}
.step-container_CQz{right:0;left:0}
.legal-text_p0a{right:5%;left:5%}
.button_BNH{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.button_k8s{border-right-width:var(--stroke1);border-left-width:var(--stroke1);border-right-color:rgba(119,119,119,.4);border-left-color:rgba(0,0,0,.4)}
.button_k8s:active{border-right-color:rgba(0,0,0,.4);border-left-color:rgba(119,119,119,.4)}
.button_k8s.focused{border-right-color:rgba(119,119,119,.6);border-left-color:rgba(0,0,0,.6)}
.children_HxX{padding-right:20rem;padding-left:0}
.label_KyX{margin-left:10rem;margin-right:0}
.icon_vAF{margin-right:10rem;margin-left:0}
.foldout-button_Ugi{text-align:right;justify-content:flex-end}
.arrow_wFy{margin-left:4rem;margin-right:0}
.slider_HvX{border-right-width:var(--stroke2);border-left-width:var(--stroke2)}
.value_Ob7{right:0;left:0}
.swatch-alpha_MYB{margin-left:4rem;margin-right:0}
.text-input_Y20{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.fps-display_t30{left:10px;right:auto}
.value_vNu{text-align:left}
.debug-ui_M_y{right:10rem;left:auto}
.header_HpJ div{margin-left:28rem;margin-right:0}
.header_HpJ div:last-child{margin-left:0;margin-right:0}
.shortcut_Sez [class^=control-binding]:last-child [class^=button-text]{margin-left:0;margin-right:0}
.field_eKJ{border-top-right-radius:calc(.5*var(--toolbarFieldHeight));border-top-left-radius:calc(.5*var(--toolbarFieldHeight));border-bottom-right-radius:calc(.5*var(--toolbarFieldHeight));border-bottom-left-radius:calc(.5*var(--toolbarFieldHeight))}
.legacy-interface .field_eKJ{border-right-width:var(--toolbarFieldBorderWidth);border-left-width:var(--toolbarFieldBorderWidth);border-right-color:var(--toolbarFieldBorderColor);border-left-color:var(--toolbarFieldBorderColor);border-top-right-radius:calc(var(--toolbarFieldRadius) + var(--stroke2));border-top-left-radius:calc(var(--toolbarFieldRadius) + var(--stroke2));border-bottom-right-radius:calc(var(--toolbarFieldRadius) + var(--stroke2));border-bottom-left-radius:calc(var(--toolbarFieldRadius) + var(--stroke2))}
.field_eKJ.focused{border-right-color:var(--focusedColor);border-left-color:var(--focusedColor)}
.editor .field_eKJ.focused{border-right-color:var(--editorFocusedColor);border-left-color:var(--editorFocusedColor)}
.content_syM{border-top-right-radius:calc(.5*var(--toolbarFieldHeight));border-top-left-radius:calc(.5*var(--toolbarFieldHeight));border-bottom-right-radius:calc(.5*var(--toolbarFieldHeight));border-bottom-left-radius:calc(.5*var(--toolbarFieldHeight))}
.legacy-interface .content_syM{border-top-right-radius:var(--toolbarFieldInnerRadius);border-top-left-radius:var(--toolbarFieldInnerRadius);border-bottom-right-radius:var(--toolbarFieldInnerRadius);border-bottom-left-radius:var(--toolbarFieldInnerRadius)}
.divider_GbU{border-right-style:solid;border-right-width:var(--toolbarFieldBorderWidth);border-right-color:var(--toolbarFieldBorderColor)}
.hint_gUV{right:calc(-6rem*(1 - var(--fontScaleChange)));left:auto}
.hint-right_jg4{left:calc(-6rem*(1 - var(--fontScaleChange)));right:auto}
.button_w1a.play-pause_Z_u{padding-right:1rem;padding-left:0;border-top-right-radius:var(--toolbarFieldInnerRadius);border-bottom-right-radius:var(--toolbarFieldInnerRadius)}
.button_w1a.play-pause-new_AIs{padding-right:1rem;padding-left:0;border-top-right-radius:calc(.5*var(--toolbarFieldHeight));border-top-left-radius:calc(.5*var(--toolbarFieldHeight));border-bottom-right-radius:calc(.5*var(--toolbarFieldHeight));border-bottom-left-radius:calc(.5*var(--toolbarFieldHeight))}
.button_w1a.speed_O0e{border-top-left-radius:var(--toolbarFieldInnerRadius);border-bottom-left-radius:var(--toolbarFieldInnerRadius)}
.button_w1a.speed-new_qhh{border-top-right-radius:calc(.5*var(--toolbarFieldHeight));border-top-left-radius:calc(.5*var(--toolbarFieldHeight));border-bottom-right-radius:calc(.5*var(--toolbarFieldHeight));border-bottom-left-radius:calc(.5*var(--toolbarFieldHeight))}
.date-time-container-new_Vwj{border-top-right-radius:calc(.5*var(--toolbarFieldHeight));border-top-left-radius:calc(.5*var(--toolbarFieldHeight));border-bottom-right-radius:calc(.5*var(--toolbarFieldHeight));border-bottom-left-radius:calc(.5*var(--toolbarFieldHeight))}
.date-time_mlZ{right:0;left:0}
.time-period_Qyj{text-align:right;margin-left:.5em;margin-right:0}
.paused-label_YTz{right:0;left:0}
.icon_OPJ{margin-left:10rem;margin-right:0}
.button_Qvi{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.icon_Z6Y{margin-left:10rem;margin-right:0}
.label_yYE{margin-left:6rem;margin-right:0}
.paradox-panel_iFS{border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius);border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.header_MiJ{border-top-left-radius:var(--panelRadius);border-top-right-radius:var(--panelRadius)}
.logo_opg{margin-left:10rem;margin-right:0}
.content_VTM{padding:6rem 12rem 12rem 12rem}
.avatar-mask_EqN{margin-left:12rem;margin-right:0}
.button-row_LTO>*+*{margin-right:12rem;margin-left:0}
.button-row_LTO{justify-content:flex-start}
.legal-row_qI2 *+*{margin-right:var(--gap2);margin-left:0}
.legal-row_qI2{flex-direction:row-reverse}
.legal-link_Cxy{padding-right:var(--gap6);padding-left:var(--gap6)}
.master-screen_B69{right:0;left:0}
.item_Psh{border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius);border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.tab-bar_oPw button+button{margin-right:var(--tabGap);margin-left:0}
.tab_Hrb{border-top-right-radius:9rem;border-top-left-radius:9rem}
.lock_F5I{margin-right:3rem;margin-left:0}
.label_DGc{margin-left:16rem;margin-right:0}
.warning-icon_Q8e{margin-left:.5em;margin-right:0}
.value-field_yJi{border-right-width:var(--stroke2);border-left-width:var(--stroke2);border-right-color:var(--menuControlBorder);border-left-color:var(--menuControlBorder)}
.value_PW_{text-align:right}
.secondary-button_Kvj{border-right-style:solid;border-right-width:var(--stroke2);border-right-color:var(--menuControlBorder);border-top-left-radius:1rem;border-bottom-left-radius:1rem}
.panel_sI8{border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius);border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius);right:50%;left:auto}
.header_dGi{margin:-10rem -10rem 10rem -10rem;border-top-left-radius:var(--panelRadius);border-top-right-radius:var(--panelRadius)}
.label_eqn{margin-left:16rem;margin-right:0}
.button_SSl{border-right-width:var(--stroke2);border-left-width:var(--stroke2);border-right-color:var(--menuControlBorder);border-left-color:var(--menuControlBorder);text-align:right}
.value_T9z{padding-right:4rem;padding-left:0}
.string-field_clR{text-align:right}
.hint_Mwa{margin-left:6rem;margin-right:0}
.kpiLabel_afu{margin-left:10rem;margin-right:0}
.rightCol_of7{padding-right:12rem;padding-left:0}
.rightCol_of7 .section_BuC{padding-right:14rem;padding-left:0}
.sectionTitle_SJh{padding-right:2rem;padding-left:0}
.chartHeader_kkL{margin-right:auto;margin-left:0}
.graphLegend_L4Y{right:50%;left:auto}
.chart_Uah{margin-right:auto;margin-left:0}
.table_yGH{padding-left:37rem;padding-right:0}
.multiline-text_INX{flex-direction: row-reverse;}
.tdMetric_eXz{text-align:left}
.empty-state_GEy{right:0;left:0}
.beta-pill_E9M{margin-right:8rem;margin-left:0}
.breadcrumbs_xcd>*{padding-left:0;padding-right:0;flex-direction: row-reverse;}
.breadcrumbs_xcd>*:after{padding-right:16rem;padding-left:0}
.dropdown-toggle_V9z{text-align:right;flex-direction: row-reverse;}
.title-bar_CZv{flex-direction: row-reverse;}
.indicator_Xmj{margin-right:8rem;margin-left:0}
.dropdown-menu_jf2{border-right-width:var(--stroke1);border-left-width:var(--stroke1);border-right-color:var(--menuControlBorder);border-left-color:var(--menuControlBorder)}
.dropdown-item_sZT{text-align:right}
.hint_fnk{margin-left:6rem;margin-right:0}
.value_kpD{padding-right:4rem;padding-left:0}
.field_G2v.unset_Ksk .value_kpD{padding-right:8rem;padding-left:0}
.icon_Y14{margin-left:.5em;margin-right:0}
.conflict-item_r5c.tooltip_ILS{margin-right:16rem;margin-left:0}
.hint_CzH{margin-left:6rem;margin-right:0}
.button_yXv{padding:0rem 4rem 0rem 4rem}
.content_owQ{padding-right:var(--contentPaddingHorizontal);padding-left:var(--contentPaddingHorizontal)}
.toggle-button_sQk{margin-right:8rem;margin-left:0}
.progress-container_aIu{margin-right:10rem;margin-left:0}
.progress-label_dOe{right:0;left:0}
.progress-circle_kUT{right:0;left:0}
.icon_uou{margin-right:.5em;margin-left:0}
.dependency_kvS>img{margin-left:10rem;margin-right:0}
.dependency-label_H4z>div{margin-left:8rem;margin-right:0}
.dependency-children_rpG{padding-right:24rem;padding-left:0}
.details_G6M{padding:0 16rem 8rem 16rem}
.hint_KKd{margin-right:10rem;margin-left:0}
.slider_fKm{border-right-width:var(--stroke2);border-left-width:var(--stroke2);border-right-color:var(--menuControlBorder);border-left-color:var(--menuControlBorder)}
.value_hdd{margin-left:8rem;margin-right:0;text-align:left}
.hint_HoI{margin-left:6rem;margin-right:0}
.string-field_qxi{border-right-width:var(--stroke2);border-left-width:var(--stroke2);border-right-color:var(--menuControlBorder);border-left-color:var(--menuControlBorder);text-align:right}
.hint_nEs{margin-left:6rem;margin-right:0}
.toggle_H7r{padding-left:var(--gap3);padding-right:var(--gap3);border-right-width:var(--stroke2);border-left-width:var(--stroke2)}
.toggle_th_{border-right-color:var(--menuControlBorder);border-left-color:var(--menuControlBorder)}
.radio-toggle_M9z{border-right-color:var(--menuControlBorder);border-left-color:var(--menuControlBorder)}
.hint_hz7{margin-left:6rem;margin-right:0}
.option-page-sub-header_FIo{margin-right:10rem;margin-left:0}
.tab_P7S{border-right-width:var(--stroke2);border-left-width:var(--stroke2);border-right-color:var(--menuBorderColor2);border-left-color:var(--menuBorderColor2)}
.tab_P7S+.tab_P7S{border-right-width:0}
.tab_P7S.first_vLK{border-top-right-radius:4rem;border-bottom-right-radius:4rem}
.tab_P7S.last_BSJ{border-top-left-radius:4rem;border-bottom-left-radius:4rem}
.warning-icon_Y_M{margin-left:.5em;margin-right:0}
.info-column_uQ0{border-right-style:solid;border-right-width:var(--stroke1);border-right-color:var(--menuBorderColor1)}
.search-input_Z06{padding:12rem 24rem 12rem 48rem;border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius);border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.gamepad .search-input_Z06{padding-left:128rem;padding-right:0}
.search-input_Z06.focused{border-right-color:var(--menuControlBorder);border-left-color:var(--menuControlBorder)}
.search-input-clear_VxJ{left:0;right:auto;padding:0 10rem 0 15rem}
.hint_Oz8{margin-left:6rem;margin-right:0}
.hint_Oz8.clear-input-hint_m6F{left:46rem;right:auto}
.menu_hb1{margin-left:12rem;margin-right:0;border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius);border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.item_pq7{text-align:right}
.detail_eTp{border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius);border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.menu-item-right_vNX{margin-right:8rem;margin-left:0}
div+.warning-icon_q2S{margin-right:.5em;margin-left:0}
.pause-menu_uzz{right:-1px;left:-1px}
.version_Vtb{right:10rem;left:auto}
.group-container_Fl2{right:0;left:auto}
.hint-label_c1x{margin-right:6rem;margin-left:0}
.infomode-item_K8b{border-top-right-radius:var(--panelRadiusInnerSIP);border-top-left-radius:var(--panelRadiusInnerSIP);border-bottom-right-radius:var(--panelRadiusInnerSIP);border-bottom-left-radius:var(--panelRadiusInnerSIP);text-align:right}
.checkbox_JWP{margin-right:6rem;margin-left:0}
.color-legend-item__ty{margin:2rem 0 2rem 13rem}
.gradient_HaQ{margin:2rem 6rem 0 6rem}
.type_puL{margin-right:4rem;margin-left:0}
.hint_R8p{margin:-1em 6rem -1em 0}
.slider_Pjj.focused .thumb_skm{border-right-width:var(--stroke3);border-left-width:var(--stroke3)}
.infomode-slider-item_U3n{border-top-right-radius:var(--panelRadiusInnerSIP);border-top-left-radius:var(--panelRadiusInnerSIP);border-bottom-right-radius:var(--panelRadiusInnerSIP);border-bottom-left-radius:var(--panelRadiusInnerSIP);text-align:right}
.value_WOj{margin-left:12rem;margin-right:0}
.row_S2v{flex-direction:row-reverse}
.row_Pqo{flex-direction:row-reverse}
.title-column_u4_{flex-direction:row-reverse}
.item_fWX{flex-direction:row-reverse}
.total-content_GKQ{flex-direction:row-reverse}
.table-header_qcq{flex-direction:row-reverse}
.header_cPd{flex-direction:row-reverse}
.tax-slider_HNg{flex-direction:row-reverse}
.slider-item_pCt{flex-direction:row-reverse}
.header_hMN{flex-direction:row-reverse}
.label_IRx{flex-grow:0}
.left-icon_fKY{margin-left:2rem;margin-right:-0.3em}
.icon-label_J_h{flex-direction:row-reverse}
.icon_W7O{margin-left:2rem;margin-right:0}
.bar_nW3{margin:6rem 0 2rem 0}
.overlay_UV7{right:0;left:auto}
.content_1xS{border-top-right-radius:var(--panelRadiusInnerSIP);border-top-left-radius:var(--panelRadiusInnerSIP);border-bottom-right-radius:var(--panelRadiusInnerSIP);border-bottom-left-radius:var(--panelRadiusInnerSIP)}
.content_1xS.focusable-border_rVm{border-right-width:var(--stroke2);border-left-width:var(--stroke2)}
.content_1xS.focusable-border_rVm.focused{border-right-color:var(--focusedColor);border-left-color:var(--focusedColor)}
.compact_Ig4 .content_1xS{padding:2rem 4rem 0 4rem}
.bar-chart_tZ6{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.requirement-field_e7h{border-right-color:var(--requirementFieldColor);border-left-color:var(--requirementFieldColor)}
.progress-bounds_MkW{right:0;left:auto}
.content_OHh{padding:0 2.25em 0 .75em}
.icon_IKb{right:.5em;left:auto}
.checkmark_Nhp{margin-left:.25rem;margin-right:.5em}
.title_grF{margin:4rem 4rem 4rem 12rem}
.main_F2U{padding:5rem 8rem 7rem 8rem}
.balloon_ltu.locked_UbY .main_F2U{padding-left:30rem;padding-right:0}
.lock_Gqk{left:9rem;right:auto}
.requirements_dsk{padding:2rem 8rem 0 8rem}
.lock_eZg{right:26rem;left:auto}
.infomodes-panel_B0O{border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.lock_OBe{left:4rem;right:auto}
.hint_XjU{right:-6rem;left:auto}
.button_zQz{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.button_zQz+.button_zQz{margin-right:var(--buttonGap);margin-left:0}
.button_zQz.focused{border-right-width:var(--stroke1);border-left-width:var(--stroke1);border-right-color:var(--editorFocusedColor);border-left-color:var(--editorFocusedColor)}
.button_wKY{margin-right:8rem;margin-left:0;border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.button_wKY.focused{border-right-width:var(--stroke1);border-left-width:var(--stroke1);border-right-color:var(--editorFocusedColor);border-left-color:var(--editorFocusedColor)}
.slider-container_Fkn{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.aside_uAL>*{margin-right:48rem;margin-left:0}
.aside_uAL:last-child>:last-child{margin-left:0;margin-right:0}
.modes_Bd5>*{margin-right:16rem;margin-left:0}
.inspector-modes_ur5{margin-left:8rem;margin-right:0}
.inspector-modes_ur5>*{margin-right:16rem;margin-left:0}
.inspector-modes_ur5>:last-child{margin-left:0;margin-right:0}
.color-field_due{border-right-width:var(--stroke2);border-left-width:var(--stroke2)}
.color-field_due:hover{border-right-color:var(--hoverColorNormal);border-left-color:var(--hoverColorNormal)}
.color-field_due:active{border-right-color:var(--activeColorNormal);border-left-color:var(--activeColorNormal)}
.color-field_due.focused{border-right-color:var(--focusedColor);border-left-color:var(--focusedColor)}
.color-field_due.selected{border-right-color:var(--selectedColor);border-left-color:var(--selectedColor)}
.color-picker-container_Sj5{border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius);border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.hint_v_n{right:0rem;left:0rem}
.unlock-highlight-badge_yPU{border-top-left-radius:4rem}
.button_KVN+.button_KVN{margin-right:var(--gap3);margin-left:0}
.badge_IEE{left:0;right:auto;border-top-left-radius:4rem}
.button_yDV+.button_yDV{margin-right:var(--gap3);margin-left:0}
.badge_aqf{left:0;right:auto;border-top-left-radius:4rem}
.label_RZX{margin-left:10rem;margin-right:0}
.start-button_F6t{border-top-left-radius:0;border-bottom-left-radius:0}
.end-button_ztm{border-top-right-radius:0;border-bottom-right-radius:0}
.slider_k5B{margin-right:10rem;margin-left:0}
.item_RBL{border-top-right-radius:var(--panelRadiusInner);border-top-left-radius:var(--panelRadiusInner);border-bottom-right-radius:var(--panelRadiusInner);border-bottom-left-radius:var(--panelRadiusInner)}
.item-content__FJ{padding:4rem 12rem 4rem 4rem}
.label_EcW{margin-left:5rem;margin-right:0}
.content_I1Y{margin-right:var(--gap3);margin-left:0}
.content_I1Y>:first-child{margin-right:0!important;margin-left:0}
.arrow-button_V0s:last-child{margin-left:-4rem;margin-right:0}
.color-field_zGk.focused{border-right-color:var(--textColorHighlight);border-left-color:var(--textColorHighlight)}
.tool-options-panel_Se6{border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius);border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.hints_R2B{right:-4rem;left:auto}
.hint_Bep{margin:2rem 0 6rem 0}
.spinner_TZP{margin-right:8rem;margin-left:0}
.weather_dXo{border-top-right-radius:calc(.5*var(--toolbarFieldHeight));border-bottom-right-radius:calc(.5*var(--toolbarFieldHeight))}
.legacy-interface .weather_dXo{border-top-right-radius:var(--toolbarFieldInnerRadius);border-bottom-right-radius:var(--toolbarFieldInnerRadius)}
.season_js3{border-top-left-radius:calc(.5*var(--toolbarFieldHeight));border-bottom-left-radius:calc(.5*var(--toolbarFieldHeight))}
.legacy-interface .season_js3{border-top-left-radius:var(--toolbarFieldInnerRadius);border-bottom-left-radius:var(--toolbarFieldInnerRadius)}
.season-hidden_Y_1 .weather_dXo{border-top-left-radius:var(--toolbarFieldInnerRadius);border-bottom-left-radius:var(--toolbarFieldInnerRadius)}
.new-divider_U0w{margin-right:10rem;margin-left:0}
.hint_l3s{right:0;left:auto}
.button_hIJ{margin-left:4rem;margin-right:0}
.hint_LGc{right:0;left:auto}
.header_h0B{padding-left:calc(var(--foldoutPadding)*2);padding-right:0}
.category_Zf1>.header_h0B>.icon_pQQ{margin-left:var(--foldoutPadding);margin-right:0}
.icon_l_s{margin-left:var(--foldoutPadding);margin-right:0}
.hint_o1P{margin:0 -4rem 0 6rem}
.dropdown-toggle_oMB{text-align:right}
.indicator_czv{margin-right:8rem;margin-left:0}
.dropdown-menu_m7l{border-right-width:var(--stroke1);border-left-width:var(--stroke1);border-right-color:var(--menuControlBorder);border-left-color:var(--menuControlBorder)}
.dropdown-item_JVW{text-align:right}
.cinematic-camera-main-panel_jpU{border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.curve-editor-wrapper__lJ.focused{border-right-width:var(--stroke1);border-left-width:var(--stroke1);border-right-color:var(--accentColorDark-focused);border-left-color:var(--accentColorDark-focused)}
.curve-selector_YdT{margin-right:10rem;margin-left:0}
.curve-controls_AqW{left:10rem;right:auto}
.icon__8f+.label_Heh{margin-right:10rem;margin-left:0}
.property-component_Y36{margin-right:10rem;margin-left:0}
.property-component-indicator_TYv{margin-left:4rem;margin-right:0}
.hint_qPd{right:0;left:auto;margin-left:10rem;margin-right:0}
.hint_rNg{margin:-0.8335em 0 -0.8335em 6rem}
.curve-timeline-editor_pYg{padding-right:1px;padding-left:1px}
.wrapper_aL2.focused{border-right-width:var(--stroke1);border-left-width:var(--stroke1);border-right-color:var(--accentColorDark-focused);border-left-color:var(--accentColorDark-focused)}
.hint_liM{right:0;left:auto;margin-left:10rem;margin-right:0}
.cinematic-camera-slider_yuq.cinematic-camera-slider_yuq{margin-right:20rem;margin-left:0}
.value_uvb{margin-right:10rem;margin-left:0}
.section_sop{border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius);border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.legacy-interface .section_sop{border-right-width:var(--stroke2);border-left-width:var(--stroke2);border-right-color:var(--sectionBorderColor);border-left-color:var(--sectionBorderColor)}
.first_l25{border-top-right-radius:calc(var(--panelRadius) - 2rem);border-top-left-radius:calc(var(--panelRadius) - 2rem)}
.last_ZNw{border-bottom-right-radius:calc(var(--panelRadius) - 2rem);border-bottom-left-radius:calc(var(--panelRadius) - 2rem)}
.button-row_odR button+button{margin-right:10rem;margin-left:0}
.cloud-picker_mqV{border-top-right-radius:var(--panelRadiusInner);border-top-left-radius:var(--panelRadiusInner);border-bottom-right-radius:var(--panelRadiusInner);border-bottom-left-radius:var(--panelRadiusInner)}
.cloud-picker-dropdown_ibN{padding-right:8rem;padding-left:0}
.list-hint_bZz{right:0;left:auto;margin-left:20rem;margin-right:0}
.cinematic-panel-layout_e2g{margin-left:10rem;margin-right:0}
.input_JvC{text-align:left}
.input_JvC:active,.input_JvC:focus,.input_JvC.active{border-right-color:var(--accentColorLight);border-left-color:var(--accentColorLight)}
.hint_zmA{margin:-0.8335em 0 -0.8335em 2rem}
.dropdown_pJu{margin-right:auto;margin-left:0}
.hint_t2G{margin:-0.8335em -2rem -0.8335em 4rem}
.game-icon-button-group_RE4{margin-right:6rem;margin-left:0}
.toggle-field_D6P{margin-right:6rem;margin-left:0}
.hint_ef0{margin:-0.8335em 0 -0.8335em 2rem}
.container_X0Y{padding:8rem 0 0 6rem}
.title_Ymv{margin-right:6rem;margin-left:0}
.draggable_ujB{right:50rem;left:calc(70rem*var(--fontScale))}
.container_X0Y>.children_OGU>.container_X0Y{margin:0 0 0 -6rem}
.container_X0Y>.children_OGU>.container_X0Y .draggable_ujB{right:50rem;left:auto}
.dummy-toggle_QBX{margin-right:5rem;margin-left:0}
.label_fnL{text-align:right}
.photo-mode-content_LMM{border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius);padding:0 0 10rem 0}
.button-panel_dnD button{margin-left:25rem;margin-right:25rem}
.cinematic-camera-button_ctq{right:6rem;left:auto}
.tab-bar_wDc{padding:5rem 20rem 0 20rem}
.tab-button_D0T{border-top-right-radius:4rem;border-top-left-radius:4rem}
.tab-button_D0T+.tab-button_D0T{margin-right:var(--gap3);margin-left:0}
.footer-button-hint_poK{left:36rem;right:auto}
.hint_XyY{margin-left:6rem;margin-right:0}
.drag-handle_enz.left_jHP{right:0;left:auto}
.drag-handle_enz.right_fxN{left:0;right:auto}
.drag-handle_enz.up_dRq{right:0;left:0}
.drag-handle_enz.down_Cow{right:0;left:0}
.game-mode-card_LcY{margin-left:var(--gap8);margin-right:0}
.game-mode-card_LcY+.game-mode-card_LcY{margin-right:var(--gap8);margin-left:0}
.game-mode-card_LcY+.game-mode-card_LcY:last-child{margin-left:0;margin-right:0}
.game-mode-card_LcY [class*=overlay]{left:12rem;right:auto}
.content_r5T{margin-right:24rem;margin-left:24rem}
.image_x88{margin-right:-24rem;margin-left:-24rem}
.description_FGM{padding-right:24rem;padding-left:24rem;margin-right:-24rem;margin-left:-24rem}
.rules_kTR li{padding-right:8rem;padding-left:0}
.rules_kTR li:before{margin-left:16rem;margin-right:0}
.field_zMw{border-right-width:var(--stroke2);border-left-width:var(--stroke2);border-top-right-radius:calc(.5em + 12rem);border-top-left-radius:calc(.5em + 12rem);border-bottom-right-radius:calc(.5em + 12rem);border-bottom-left-radius:calc(.5em + 12rem)}
.field_zMw.focused{border-right-color:var(--focusedColor);border-left-color:var(--focusedColor)}
.header__eC{padding:5rem 13rem 5rem 10rem;border-top-right-radius:calc(.5em + 11rem);border-bottom-right-radius:calc(.5em + 11rem)}
.icon_Aag+.label_aUL{margin-right:12rem;margin-left:0}
.content_KQe{padding:5rem 14rem 5rem 16rem;text-align:left}
.value-icon_BcL{margin-left:2rem;margin-right:0}
.field_xlu{margin-right:8rem;margin-left:0}
.field_xlu:first-child{margin-right:0;margin-left:0}
.header_iiq{margin-left:2rem;margin-right:0}
.label_BcU{margin-left:4rem;margin-right:0}
.icon_lom+.label_BcU{margin-right:4rem;margin-left:0}
.thumbnail-container_JcP{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.vignette_Gss{right:0;left:0}
.theme-icon__ST{left:7rem;right:auto}
.state-icon_Owl{left:10rem;right:auto}
.prerequisites_zXb{right:10rem;left:auto}
.hint_TVt{right:6rem;left:auto}
.map-grid_EhO{border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius);border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.filters_sIw{padding:16rem 16rem 0 16rem}
.content_V7r{margin-left:5rem;margin-right:0}
.item_tYE{flex-direction:row-reverse}
.page_oZR{right:0;left:0}
.step_QIP{right:0;left:0}
.detail_OCx{margin-right:12rem;margin-left:0}
.tab_COL{margin-left:10rem;margin-right:0}
.tab_COL:last-child{margin-left:0;margin-right:0}
.label_VSW{margin-left:16rem;margin-right:0}
.hint-right_k5k{margin-right:6rem;margin-left:0}
.hint-left_Bnq{margin-left:6rem;margin-right:0}
.hint_crv{margin:0 6rem 0 -4rem}
.hint_crv.dropdown-item-hint_AcF{margin:0 -3rem 0 6rem}
.theme-icon_jJ9{margin-left:8rem;margin-right:0}
.hint_Gtz{margin:0 6rem 0 -4rem}
.hint_Gtz.dropdown-item-hint_ia7{margin:0 -3rem 0 6rem}
.toggle_ATa{border-right-color:var(--menuControlBorder);border-left-color:var(--menuControlBorder);margin-right:6rem;margin-left:0}
.radio-toggle_TY5{border-right-color:var(--menuControlBorder);border-left-color:var(--menuControlBorder);margin-right:6rem;margin-left:0}
.game-options_iDr{border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius);border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.city-name-field_L2K{flex-direction:row-reverse;border-right-width:var(--stroke2);border-left-width:var(--stroke2);border-right-color:var(--menuControlBorder);border-left-color:var(--menuControlBorder)}
.dice-button_W27{border-right-style:solid;border-right-width:var(--stroke2);border-right-color:var(--menuControlBorder);border-top-left-radius:1rem;border-bottom-left-radius:1rem}
.city-name-field_H7e{flex-direction:row-reverse}
.input_Hft{text-align:right}
.theme-icon_h7K{margin-left:8rem;margin-right:0}
.main-row_a1n{flex-direction:row-reverse}
.info-column_IaC{margin-right:24rem;margin-left:0;padding-right:24rem;padding-left:0;border-right-style:solid;border-right-width:var(--stroke1);border-right-color:var(--menuBorderColor1);text-align:right}
.info-title_oAQ{text-align:right}
.info-description_NL4{text-align:right}
.tutorial-options-title_qO8{padding:12rem 16rem 0 0}
.save-list_gdH{border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius);border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.save-slot-list_QCI{border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius);border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.name-field_c6v{padding:16rem 0 24rem 0}
.step_buR{right:0;left:0}
.detail_T2m{margin-right:12rem;margin-left:0}
.asset-category-tab-bar_IGA{padding:10rem 20rem 0 20rem}
.legacy-interface .asset-category-tab-bar_IGA{padding:5rem 20rem 0 20rem}
.tab-icon_YCN{margin-right:-10rem;margin-left:0}
.lock_4IG{right:5rem;left:auto}
.close-button_kMj{margin-left:-10rem;margin-right:0}
.button_Yym{border-top-right-radius:4rem;border-top-left-radius:4rem}
.item-inner_NKx{right:0rem;left:0rem;border-top-right-radius:4rem;border-top-left-radius:4rem}
.highlight_Y8Z{left:0;right:auto}
.lock_HjE{left:2rem;right:auto}
.field_AjF{flex-direction:row-reverse}
.content_dov{margin-right:5rem;margin-left:0}
.value-icon_Yob{margin-left:2rem;margin-right:0}
.icon_tiy+.value_Yc3{margin-right:2rem;margin-left:0}
.category-details_Y48 .scrollable_kd5>div:first-child{padding-left:20rem;padding-right:0}
.title-bar_I7O{border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius)}
.title_qub{text-align:right;margin-left:10rem;margin-right:0}
.unique_Hww{text-align:right}
.construction-cost-icon_hgB{margin-right:8rem;margin-left:-1rem}
.row_H0d:last-child{border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.content_rep{border-bottom-right-radius:0;border-bottom-left-radius:0}
.content_rep>div{padding:0 20rem 0 0}
.scroll-content_CZt{padding-left:20rem;padding-right:0}
.preview-container_sPA{margin-left:16rem;margin-right:0}
.stats-row_Q3F{border-bottom-right-radius:0;border-bottom-left-radius:0}{flex-direction:row-reverse}{justify-content:flex-start}
.last-row_N7W{border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.item-grid_Yva{padding:0 16rem 0 0;flex-direction:row-reverse}
.item-inner__PQ{right:calc(var(--assetMenuItemGap)/-2);left:calc(var(--assetMenuItemGap)/-2)}
.highlight_jiw{left:0;right:auto}
.description_ZQn p {display:block!important;width:100%!important;text-align:right!important;}
.lock_DDu{left:2rem;right:auto}
.dlc_Qm3{left:2rem;right:auto}
.theme_RDs{right:2rem;left:auto}
.unique-asset_Xt6{right:12rem;left:12rem}
.not-enough-money-badge_yev{right:12rem;left:12rem}
.page-indicators_utY{padding-left:4rem;padding-right:0}
.hint_Tu4{right:-10rem;left:auto}
.hint-tooltip_zvY{margin-right:10rem;margin-left:0}
.hints_v_M.back_VjD{margin-left:-10rem;margin-right:0}
.hint_ByX{margin-left:10rem;margin-right:0}
.chirp-layout_IRk{flex-direction:row-reverse}
.content_ysS{margin-right:10rem;margin-left:0}
.header_eEy{flex-direction:row-reverse}
.sender_lDZ{text-align:right}
.date_GKh{margin-right:8rem;margin-left:0}
.message_Y0C{text-align:right;display:flex!important;flex-direction:row-reverse!important;}
.footer_3qO{flex-direction:row-reverse}
.like-button_LNZ{margin-right:3rem;margin-left:0}
.scrollable_SAp{padding-right:var(--contentPadding)}
.select-hint_Y13{right:16rem;left:auto}
.likes-hint_Pko{margin:-0.8335em 6rem -0.8335em -6rem}
.container_Z2a{border-right-width:var(--stroke3);border-left-width:var(--stroke3)}
.icon-container_FJv{margin-left:16rem;margin-right:0}
.icon_b9Y{right:18rem;left:auto}
.lock_ezp{right:75rem;left:auto}
.demand-factors_RlK{padding:0 32rem 0 6rem}
.icon_d3_{margin-left:10rem;margin-right:0}
.info-column_dEc{margin-right:6rem;margin-left:0}
.city-policy_QlE{padding:12rem 18rem 12rem 24rem}
.slider_RcP{margin-left:32rem;margin-right:0}
.slider_RcP.gamepad_BRZ{margin-left:10rem;margin-right:0}
.icon_pZC+.label_SXQ{margin-right:16rem;margin-left:0}
.control_box>.label_SXQ{margin-left:16rem;margin-right:0;text-align:left}
.control_box{position:relative;min-height:20rem;flex-direction:row-reverse}
.slider_RcP{margin-left:28rem}
.resource-item_oLG{flex-direction:row-reverse}
.data-column_k1t{border-left-style:none;border-left-width:0;border-right-style:solid;border-right-width:var(--stroke2);border-right-color:var(--dividerColor)}
.category_nho{margin-left:auto;margin-right:0}
.header_HpJ{flex-direction:row-reverse}
.title_lCJ{margin-right:0;margin-left:0}
.shortcut_Sez{margin-right:28rem;margin-left:0}
.description_dNa{text-align:right;display:flex!important;flex-direction:row-reverse!important;}}
.content_Epe{flex-direction:row-reverse}
.left_MRp{flex-direction:row-reverse}
.field_MBO{flex-direction: row-reverse;}
.label_SXQ{text-align:right}
.right_Xny{justify-content:flex-start}
.tab-bar_oPw{flex-direction:row-reverse}
.tab-bar_oPw button+button{margin-left:0;margin-right:var(--tabGap)}
.milestone-page_dL2{flex-direction:row-reverse}
.milestone-list_C7c{margin-right:0;margin-left:6rem}
.unlock-detail_LWQ{margin-left:0;margin-right:6rem}
.budget-page_SIZ{flex-direction:row-reverse}
.main-column_unC{margin-left:0;margin-right:6rem}
.info-column_K89{margin-left:0;margin-right:6rem}
.taxation-page_hmd{flex-direction:row-reverse}
.info-column_e7N{margin-left:0;margin-right:6rem}
.taxation-item_p0I{flex-direction:row-reverse}
.service-page_a6r{flex-direction:row-reverse}
.list-column_PCc{margin-right:0;margin-left:6rem}
.info-column_oLC{margin-left:0;margin-right:6rem}
.transportation-overview-page_NsJ{flex-direction:row-reverse}
.types_Mco{margin-right:0;margin-left:6rem}
.legends_mcP{flex-direction:row-reverse}
.content_BIL{flex-direction:row-reverse}
.graph_Qba{margin-left:0;margin-right:6rem}
.icon_xRc{margin-right:0;margin-left:var(--foldoutPadding)}
.label_VRN{text-align:right}
.container_G2A{flex-direction:row-reverse}
.item_JFN{flex-direction:row-reverse}
.icon_HoD{margin-right:0;margin-left:10rem}
.title_sB9{text-align:right}
.field_Edk{margin-left:0;margin-right:10rem}
.total-content_gSd{flex-direction:row-reverse}
.total-label_mVx{text-align:right}
.production-page_A9T{flex-direction:row-reverse}
.resource-detail_jTA{margin-left:0;margin-right:15rem}
.color-field_jwA{margin-left:0;margin-right:16rem}
.hint_DZH{margin-left:10rem;margin-right:0}
.info-column_G8F{margin-right:6rem;margin-left:0}
.money-field_bzk{text-align:left;justify-content:flex-start;flex-direction:row-reverse}
.header__ZM{flex-direction:row-reverse}
.money-field_bzk .header__ZM{flex-direction:row-reverse}
.sign__wn{margin-left:.25em;margin-right:0}
.content_pa5{text-align:left}
.content_N5U{margin-right:10rem;margin-left:0}
.legend-color_jK2{margin-left:.75em;margin-right:0}
.legacy-interface .value-column_Tid{border-right-style:solid;border-right-width:var(--stroke2);border-right-color:rgba(0,0,0,0)}
.header__ZM .value-column_Tid{border-right-color:var(--dividerColor)}
.value-column-divider_afM{left:0;right:auto}
.legacy-interface .value-column-divider_afM{border-right-style:solid;border-right-width:var(--stroke2);border-right-color:var(--dividerColor)}
.main-column_unC{margin-right:6rem;margin-left:0}
.info-column_K89{margin-right:6rem;margin-left:0}
.scrollable_WWI>div{padding-left:0!important;padding-right:0}
.slider-column_kts{padding:24rem 36rem 24rem 24rem}
.slider-column_kts.gamepad_Gvj{padding-left:10rem;padding-right:0}
.limit_ZPi{text-align:left}
.less-label_ZOG{text-align:right}
.more-label_PtR{text-align:left}
.button-column_mFb{padding:12rem 0 12rem 12rem}
.slider-hint_NMq{margin:-0.8335em 0 -0.8335em 10rem}
.button-hint_qO6{margin-left:10rem;margin-right:0}
.left-edge_Rrm{right:0;left:auto;border-top-right-radius:calc(.5*var(--trackSize));border-bottom-right-radius:calc(.5*var(--trackSize))}
.right-edge_ocL{left:0;right:auto;border-top-left-radius:calc(.5*var(--trackSize));border-bottom-left-radius:calc(.5*var(--trackSize))}
.interest-rate-column_jcI{border-right-style:solid;border-right-width:var(--stroke2);border-right-color:var(--dividerColor)}
.monthly-cost-column_BPo{border-right-style:solid;border-right-width:var(--stroke2);border-right-color:var(--dividerColor)}
.strikethrough-line_Yh8{right:0;left:0}
.summary-column_Wm0{margin-left:20rem;margin-right:0}
.info-column_c8_{margin-right:6rem;margin-left:0}
.overwrite-legacy .header_NuW{border-top-right-radius:10rem;border-top-left-radius:10rem}
.overwrite-legacy .content_aH3{border-bottom-right-radius:10rem;border-bottom-left-radius:10rem}
.resource-label_XDu{right:50%}
.resource-label_XDu .label_P51{margin-right:6rem;margin-left:0}
.data-column_k1t{border-right-style:solid;border-right-width:var(--stroke2);border-right-color:var(--dividerColor)}
.label_EaK{margin-left:10rem;margin-right:0}
.label_YNp{margin-left:10rem;margin-right:0}
.label_JSO{margin-left:10rem;margin-right:0}
.title-bar_V5N{padding:6rem 16rem 6rem 10rem}
.label_FUE{margin-left:10rem;margin-right:0}
.resource-detail_jTA{margin-right:15rem;margin-left:0}
.legacy-interface .resource-detail_jTA{margin-right:6rem;margin-left:0}
.field_s_O{margin-right:10rem;margin-left:0}
.budget-item_b_g{flex-direction:row-reverse}
.label_vC7{text-align:right}
.slider-item_pCt.gamepad_oWK{padding:7.5rem 12rem 7.5rem 12rem}
.value_jjh{margin-right:160rem;margin-left:0}
.slider_TyY{margin-right:8rem;margin-left:0}
.select-hint_oco{margin-left:10rem;margin-right:0}
.hint_LNW{margin-left:10rem;margin-right:0}
.icon_HoD{margin-left:10rem;margin-right:0}
.title_sB9{text-align:right}
.field_Edk{margin-right:10rem;margin-left:0}
.value-column-divider_PmA{left:0;right:auto;border-right-style:solid;border-right-width:var(--stroke2);border-right-color:var(--dividerColor)}
.list-column_PCc{margin-left:6rem;margin-right:0}
.info-column_oLC{margin-right:6rem;margin-left:0}
.rate_lAq{text-align:left;margin-left:8rem;margin-right:0}
.slider-column_XmW{padding:4rem 4rem 4rem 22rem;border-right-style:solid;border-right-width:var(--stroke2);border-right-color:var(--dividerColor)}
.estimate-column_DQB{border-right-style:solid;border-right-width:var(--stroke2);border-right-color:var(--dividerColor)}
.icon_Eeh{margin:4rem 32rem 4rem 12rem}
.icon_vPX{margin:4rem 16rem 4rem 12rem}
.title_WQ0{text-align:right}
.toggle-button_hTU{margin-right:12rem;margin-left:12rem}
.hint_yGN{margin-left:-10rem;margin-right:0}
.locked_RSM{margin-right:16rem;margin-left:16rem}
.info-column_e7N{margin-right:6rem;margin-left:0}
.table_Gl9{right:0;left:0}
.legacy-interface .rate_U86{border-right-style:solid;border-right-width:var(--stroke2);border-right-color:var(--dividerColor)}
.legacy-interface .estimate_d79{border-right-style:solid;border-right-width:var(--stroke2);border-right-color:var(--dividerColor)}
.event-journal-entry_swm{border-right-width:var(--stroke3);border-left-width:var(--stroke3)}
.icon_TDT{margin-left:10rem;margin-right:0}
.title_CGf{text-align:right}
.date_euC{margin-right:4rem;margin-left:0}
.info_fKt{padding-right:34rem;padding-left:0}
.header_SUT{margin-right:10rem;margin-left:0}
.selected .header-content_gO7{padding-right:10rem;padding-left:0}
.item_YS9{padding-right:5rem;padding-left:0}
.selected .header-content_G37{padding-right:0rem;padding-left:0}
.label_XK3{padding:0 4rem 0 4rem;margin:0 2rem!important 0 2rem}
.category-icon_R9s{margin-left:10rem;margin-right:0}
.category-browser_Du2{margin-left:20rem;margin-right:0}
.category-title_FXV{margin-right:20rem;margin-left:0}
.menu_O_M{margin:0 0 6rem 6rem}
.avatar_Cbz{margin-left:10rem;margin-right:0}
.info-column_pYj{border-bottom-right-radius:var(--panelRadius)}
.status-icon_ftq{margin-left:5rem;margin-right:0}
.icon-label_HgD{text-align:right;justify-content:flex-end}
.link_Zls{text-align:right}
.icon_b3A{margin-left:8rem;margin-right:-2rem}
.back-button_HMQ{right:16rem;left:auto}
.hint_AvR{margin:0 -3rem 0 3rem}
.back-hint_WQz{right:50rem;left:auto}
.item_nV8{padding:10rem 16rem 10rem 12rem;text-align:right;justify-content:flex-end}
.avatar_K_x{margin-left:12rem;margin-right:0}
.hint_RGc{margin-left:6rem;margin-right:0}
.list_V2f,.detail_H5A{left:0;right:auto}
.notifications-panel_AtV{border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius);border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.scrollable_aqz{right:0;left:0}
.progress-circle_MKN{right:0;left:0}
.empty_KiN{right:0;left:auto}
.progress-bar_VAk{border-right-width:var(--stroke2);border-left-width:var(--stroke2);border-top-right-radius:calc(.5*var(--trackSize));border-top-left-radius:calc(.5*var(--trackSize));border-bottom-right-radius:calc(.5*var(--trackSize));border-bottom-left-radius:calc(.5*var(--trackSize))}
.progress-bar_VAk.focused{border-right-color:var(--focusedColor);border-left-color:var(--focusedColor)}
.progress_gG0{border-top-right-radius:calc(.5*var(--trackSize) - 2rem);border-top-left-radius:calc(.5*var(--trackSize) - 2rem);border-bottom-right-radius:calc(.5*var(--trackSize) - 2rem);border-bottom-left-radius:calc(.5*var(--trackSize) - 2rem)}
.label_D0Y{right:0;left:0}
.progress-label_SHL{right:0;left:0}
.achievement_BUQ{padding:12rem 18rem 12rem 24rem}
.content_n2n{flex-direction:row-reverse}
.left_tyE{flex-direction:row-reverse}
.right_wLd{justify-content:flex-start}
.dlc-icon_Ka8{margin-left:9rem;margin-right:-9rem}
.dev-pill__Ue{margin-right:16rem;margin-left:0}
.label_hdQ{margin-right:16rem;margin-left:0}
.info-column_Ufp{margin-right:6rem;margin-left:0}
.milestone-detail-header_CQr{border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius)}
.reward-field_SPU{border-right-width:var(--stroke2);border-left-width:var(--stroke2)}
.unlock-item_cKn{text-align:right;flex-direction:row-reverse}
.icon_dN7{margin-left:12rem;margin-right:0}
.unlock-item_cKn.small_cfi .icon_dN7{margin-right:8rem;margin-left:0}
.theme_CAs{margin-right:4rem;margin-left:0}
.scroll-hint_SOp .scroll-hint-label_T0w{margin-right:6rem;margin-left:0}
.circle_yGr{border-right-width:var(--stroke2);border-left-width:var(--stroke2)}
.item_LnT{flex-direction:row-reverse}
.title_UOA{text-align:right}
.milestone-list_C7c{margin-left:6rem;margin-right:0}
.unlock-detail_LWQ{margin-right:6rem;margin-left:0}
.gamepad-hint_EXG{margin-left:12rem;margin-right:0}
.cost_DHr{margin-right:12rem;margin-left:0}
.points-display_S2s{padding:15rem 0 15rem 4rem}
.points-icon_f8_{margin-left:6rem;margin-right:0}
.hint_ioT{margin-left:8rem;margin-right:0}
.canvas_xTK{right:0;left:auto}
.node-layer_Qxl{right:0;left:0}
.title_iof{right:6rem;left:6rem}
.cost-container_RMQ{right:6rem;left:6rem}
.cost_x8o{padding:1rem 6rem 1rem 2rem}
.legacy-interface .cost_x8o{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.hint_gGk{right:10rem;left:auto}
.lock_H9c{left:3rem;right:auto}
.list-column_KaJ{margin-left:6rem;margin-right:0}
.info-column_Za4{margin-right:6rem;margin-left:0}
.progress-bar_sYi{border-top-right-radius:calc(.5*var(--trackSize));border-top-left-radius:calc(.5*var(--trackSize));border-bottom-right-radius:calc(.5*var(--trackSize));border-bottom-left-radius:calc(.5*var(--trackSize))}
.progress_y5v{border-top-right-radius:calc(.5*var(--trackSize));border-top-left-radius:calc(.5*var(--trackSize));border-bottom-right-radius:calc(.5*var(--trackSize));border-bottom-left-radius:calc(.5*var(--trackSize))}
.network-item_tGo+.network-item_tGo{margin-right:4rem;margin-left:0}
.station-item_cOt{text-align:right;justify-content:flex-end;flex-direction:row-reverse}
.icon_Yr0{margin-left:12rem;margin-right:0}
.hint_kqJ.hint-left_PV1{right:44rem;left:auto}
.hint_kqJ.hint-right_KvE{left:44rem;right:auto}
.content_r9x.content_r9x{border-bottom-right-radius:0;border-bottom-left-radius:0;flex-direction:row-reverse}
.legend_nMX{padding:14rem 12rem 0 12rem}
.icon_xRc{margin-left:var(--foldoutPadding);margin-right:0}
.hint_U4i{margin:0 -4rem 0 6rem}
.graph_Qba{margin-right:6rem;margin-left:0}
.types_Mco{margin-left:6rem;margin-right:0}
.sort-indicator_ToO{margin-right:2rem;margin-left:0}
.input_hDw,.label_NCg{border-right-width:var(--stroke2);border-left-width:var(--stroke2);text-align:right}
.input_hDw.focused,.container_sRs.focused .label_NCg{border-right-width:var(--stroke2);border-left-width:var(--stroke2)}
.color-field_jwA{margin-right:16rem;margin-left:0}
.hint_AXQ{left:13rem;right:auto}
.schedule-button_nz2 .hint_AXQ{left:32rem;right:auto}
.lock_GRv{left:16rem;right:auto}
.center-panel-layout_X2p{right:10rem;left:10rem}
.info-menu-layout_E8i>*{margin:0 0 6rem 6rem}
.top-layout_QtO{right:10rem;left:10rem}
.info-layout_BVk{display:flex;justify-content:flex-end}
.infoview-menu_VQI{position:absolute;top:0;right:0;bottom:0;left:auto;margin-left:0;margin-right:0}
.row_OqM{flex-direction:row-reverse}
.tool-layout_SqM{right:10rem;left:10rem}
.tool-panel_V_j{right:0;left:0}
.map-tile-purchase-panel_LSa{margin-right:var(--uiScaleOffset);margin-left:var(--uiScaleOffset)}
.social-panel-layout_JFt{left:calc(10rem + var(--toolbarToggleSize) + 6rem);right:auto}
.photo-mode-panel-layout_poh{justify-content:flex-start}
.photo-mode-panel_oo_{position:absolute;left:0;right:auto;bottom:0;margin:0}
.radio-panel_otL{left:calc(10rem + var(--toolbarToggleButtonSize) + 6rem);right:auto}
.legacy-interface .radio-panel_otL{left:calc(10rem + var(--toolbarToggleSize) + 6rem);right:auto}
.universal-mod-panel_WAK{left:calc(10rem + var(--toolbarToggleButtonSize) + 6rem);right:auto}
.bp-indicator_dvA{left:calc((10rem + var(--floatingToggleSize))*2 + 10rem);right:auto}
.pause-overlay_rOw{border-right-width:var(--stroke4);border-left-width:var(--stroke4)}
.pause-text-field_tmV{border-bottom-right-radius:16rem;border-bottom-left-radius:16rem}
.button-container_AwB{padding:10rem 10rem 0 0}
.button-container_AwB>*{margin-left:10rem;margin-right:0}
.button-container_AwB>.focused>*:first-child{right:-10rem;left:auto}
.mini-panel-visible_mDg .button_H9N{border-top-left-radius:0;border-bottom-left-radius:0}
.active-infoview_J2h{padding:0 36rem 0 10rem;left:0;right:20rem;border-top-right-radius:var(--floatingToggleBorderRadius);border-bottom-right-radius:var(--floatingToggleBorderRadius);border-top-left-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.close-button_TMO{margin-right:22rem;margin-left:0}
.lock_Mbc{right:60%;left:auto}
.hint_oTi{margin-right:6rem;margin-left:0}
.header_oa2{padding:8rem 16rem 8rem 8rem;border-top-right-radius:8rem;border-top-left-radius:8rem}
.icon_t1n{margin-right:-8rem;margin-left:0}
.icon_t1n+.label_pzR{margin-right:8rem;margin-left:0}
.content_DHv{border-bottom-right-radius:8rem;border-bottom-left-radius:8rem}
.resource-icon_sHE{margin-left:8rem;margin-right:0}
.resource-value_pxT{margin-right:8rem;margin-left:0}
.problems_b5X{border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius);padding:0 16rem 10rem 16rem}
.problem_d8F{text-align:left}
.field_z8Y:first-child{margin-right:0;margin-left:0}
.field_z8Y:last-child{margin-left:0;margin-right:0}
.floating-hint_X9C{right:50%;left:auto}
.button-row_Idj button+button{margin-right:var(--buttonGap);margin-left:0}
.trophy_RwE{right:85rem;left:auto}
.big_ioj{margin-right:-170rem!important;margin-left:0}
.big_ioj .trophy_RwE{right:40rem;left:auto}
.milestone-unlock-event-panel_zd2{padding:30rem 15rem 15rem 15rem;border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius);border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.milestone-unlock-event-panel_zd2.is-victory_qM5:before{right:-578rem;left:-560rem}
.milestone-unlock-event-panel_zd2.is-victory_qM5:after{right:-16rem;left:-16rem}
.milestone-unlock-event-panel_zd2.is-victory_qM5 .cityscape_b4P{right:50%;left:auto;margin-right:-320rem;margin-left:0}
.header-layer_ChU{right:0;left:0}
.cityscape_b4P{right:50%;left:auto}
.trophy_Q30{right:50%;left:auto}
.victoryDescription_kfp{margin:0 0 30rem 0}
.content_vd9{padding:20rem 15rem 15rem 15rem}
.value_GiO{margin-right:10rem;margin-left:0}
.button_kAx{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.section_Czw{border-right-width:var(--stroke1);border-left-width:var(--stroke1);border-right-color:var(--sectionBorderColor);border-left-color:var(--sectionBorderColor)}
.section_Czw.focused{border-right-color:var(--sectionBorderColor-focused);border-left-color:var(--sectionBorderColor-focused)}
.detail-panel_qkF{right:0;left:0}
.hints_IMR.back_UcS{margin-left:-10rem;margin-right:0}
.hint_WuS{margin-left:10rem;margin-right:0}
.hint_Vox{right:50%;left:auto}
.line-visualizer-section_MKT{margin-left:6rem;margin-right:0}
.progress-bar_AtB{border-top-right-radius:calc(.25*var(--trackSize));border-top-left-radius:calc(.25*var(--trackSize));border-bottom-right-radius:calc(.25*var(--trackSize));border-bottom-left-radius:calc(.25*var(--trackSize))}
.progress_EvF{border-top-right-radius:calc(.25*var(--trackSize));border-top-left-radius:calc(.25*var(--trackSize));border-bottom-right-radius:calc(.25*var(--trackSize));border-bottom-left-radius:calc(.25*var(--trackSize))}
.label_y0j{right:0;left:0}
.progress-label_DqS{right:0;left:0}
.icon_BF2{margin-left:3rem;margin-right:0}
.concatenator_bTa{margin-right:5rem;margin-left:0}
.style--bright-blue .button_YEx.focused{border-right-color:var(--focusedColor);border-left-color:var(--focusedColor)}
.icon__uJ{margin:-11rem 0 -11rem 5rem}
.hint_bps{margin:-0.8335em 0 -0.8335em 6rem}
.icon_hE2{margin-left:3rem;margin-right:0}
.hint_IBf{margin-right:6rem;margin-left:0}
.value_A66{margin-right:4rem;margin-left:0;text-align:left}
.result_QHn{text-align:left;margin-right:4rem;margin-left:0}
.progress-bar_H27{border-top-right-radius:calc(.2*var(--trackSize));border-top-left-radius:calc(.2*var(--trackSize));border-bottom-right-radius:calc(.2*var(--trackSize));border-bottom-left-radius:calc(.2*var(--trackSize))}
.progress_Yn6{border-top-right-radius:calc(.2*var(--trackSize));border-top-left-radius:calc(.2*var(--trackSize));border-bottom-right-radius:calc(.2*var(--trackSize));border-bottom-left-radius:calc(.2*var(--trackSize))}
.bar_PEM{text-align:right;justify-content:flex-end;flex-direction:row-reverse}
.level-segment_Reo+.level-segment_Reo{margin-right:var(--gap2);margin-left:0}
.label_qUU{padding-left:10rem;padding-right:0}
.icon_rxa{margin:-13rem 5rem -13rem 0}
.label_Pzb{margin-left:5rem;margin-right:0}
.pollution_USw{padding:2.5rem 0 2.5rem 5rem}
.field_lUX{padding:0 6rem 0 10rem}
.icon__9P{margin-left:3rem;margin-right:0}
.label_vVZ{margin-left:4rem;margin-right:0}
.surplus_K6a{border-right-color:var(--highlightGreen);border-left-color:var(--highlightGreen)}
.legacy-interface .surplus_K6a{border-right-color:var(--positiveColor);border-left-color:var(--positiveColor)}
.deficit_x9b{border-right-color:var(--highlightWarningRed);border-left-color:var(--highlightWarningRed)}
.legacy-interface .deficit_x9b{border-right-color:var(--negativeColor);border-left-color:var(--negativeColor)}
.label_TkD{margin-right:10rem;margin-left:0}
.hint_ZRS{margin-left:6rem;margin-right:0}
.pad-left_Uwn{padding-right:calc(1.667em + 7rem);padding-left:0}
.pad-right_syk{padding-left:calc(1.667em + 7rem);padding-right:0}
.notification_CLy{border-top-right-radius:var(--panelRadiusInnerSIP);border-top-left-radius:var(--panelRadiusInnerSIP);border-bottom-right-radius:var(--panelRadiusInnerSIP);border-bottom-left-radius:var(--panelRadiusInnerSIP);flex-direction:row-reverse}
.label_RLF{flex-direction:row-reverse;margin-right:10rem;margin-left:0}
.badge_ooc{text-align:left;justify-content:flex-start}
.detail_dEX{border-top-right-radius:var(--panelRadiusInnerSIP);border-top-left-radius:var(--panelRadiusInnerSIP);border-bottom-right-radius:var(--panelRadiusInnerSIP);border-bottom-left-radius:var(--panelRadiusInnerSIP)}
.color_YMp{border-right-width:var(--stroke1);border-left-width:var(--stroke1);margin-right:5rem;margin-left:0}
.toggle_MTW{margin:0 0 0 10rem}
.button_UgX{border-top-right-radius:var(--panelRadiusInnerSIP);border-top-left-radius:var(--panelRadiusInnerSIP);border-bottom-right-radius:var(--panelRadiusInnerSIP);border-bottom-left-radius:var(--panelRadiusInnerSIP)}
.hint_YwG{margin-left:6rem;margin-right:0}
.icon_BuO.hint_YwG{margin:0 3rem 0 6rem}
.border-highlight_ze2.focused::before{right:0;left:0;border-right-width:var(--stroke2);border-left-width:var(--stroke2);border-right-color:var(--focusedColor);border-left-color:var(--focusedColor);border-top-right-radius:var(--panelRadiusInnerSIP);border-top-left-radius:var(--panelRadiusInnerSIP);border-bottom-right-radius:var(--panelRadiusInnerSIP);border-bottom-left-radius:var(--panelRadiusInnerSIP)}
.button_kxx+.button_kxx{margin-right:3rem;margin-left:0}
.left_X6Y{border-top-right-radius:8rem;border-bottom-right-radius:8rem}
.right_IAC{border-top-left-radius:8rem;border-bottom-left-radius:8rem}
.route-slider__kp{padding:5rem 10rem 16rem 10rem}
.button_xGY+.button_xGY{margin-right:6rem;margin-left:0}
.out-of-service_Kfh .label_y4N{margin-left:6rem;margin-right:0}
.hint_Grf{right:-0.4em;left:auto}
.tooltip-legend_y1I{margin:6rem 0 0 16rem}
.lock_Zcr{left:3rem;right:auto}
.description-section_wKs{text-align:right}
.effects-row_FPw{margin:0 0 10rem 6rem;padding-right:16rem;padding-left:16rem}
.dlc-icon_JR6{margin:.1em .1em .1em 0}
.pdxmods-section_ReT{text-align:right}
.pdxmods-icon_zCW{margin:.1em .1em .1em 0}
.pdxmods-thumb_HJ_{margin-right:4rem;margin-left:4rem}
.lock_uXt{left:11rem;right:auto}
.compact_QL9 .lock_uXt{left:3rem;right:auto}
.top_LI4.expanded_g0B{border-bottom-right-radius:0;border-bottom-left-radius:0}
.bottom_qDc{border-bottom-right-radius:3rem;border-bottom-left-radius:3rem}
.label_obe{text-align:right;margin-right:10rem;margin-left:0}
.value_vMh{text-align:left;margin-right:10rem;margin-left:0}
.checkbox_OrD{margin-right:8rem;margin-left:0}
.checkbox-hint_cQ5{margin-right:10rem;margin-left:0}
.compact-policies_qEr{margin:1rem 5rem 1rem 0}
.color-field_jc5 button:hover{border-right-width:var(--stroke2);border-left-width:var(--stroke2);border-right-color:var(--commonWhite);border-left-color:var(--commonWhite)}
.mesh-color-container_S7U img{margin-left:5rem;margin-right:0}
.mesh-color-field_rx4 button:hover{border-right-width:var(--stroke2);border-left-width:var(--stroke2);border-right-color:var(--commonWhite);border-left-color:var(--commonWhite)}
.add-button_tNX .icon_aXx{margin-left:5rem;margin-right:0}
.add-button_tNX .hint_ljH{left:calc(140rem*var(--fontScale));right:auto}
.apply-button_Z_f{margin-left:10rem;margin-right:0}
.delete-button_v28{margin-right:5rem;margin-left:0}
.hint_ljH{left:20rem;right:auto}
.household-sidebar-section_Pp8{margin-left:6rem;margin-right:0}
.item_Pjq{flex-direction:row-reverse}
.item-label_NoI{margin:0 10rem 0 4rem;text-align:right}
.icon_cU0{margin-right:2rem;margin-left:0}
.household_aFZ .icon_cU0{margin:0 4rem 8rem 0}
.badge_PNB{right:5rem;left:auto}
.avatar_R0M{margin-right:6rem;margin-left:0}
.hint_MRA{margin-left:6rem;margin-right:0}
.input_lbJ,.label_GFm{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.input_lbJ.focused,.container_Q9t.focused .label_GFm{border-right-color:var(--focusedColor);border-left-color:var(--focusedColor)}
.hints_HGp{margin-right:6rem;margin-left:0}
.hint_Kc1{margin-right:10rem;margin-left:0}
.tab-bar_Rmi{padding-right:15rem;padding-left:0}
.item_Pf8{left:0;right:auto;justify-content:flex-start;transform-origin:left}
.item-inner_Xwb{transform:scaleX(-1)}
.item-inner_Xwb>*{transform:scaleX(-1)}
.chirp-layout_xHZ{border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius);border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.button_iKo.emergency-mode_MW7{border-right-width:var(--stroke2);border-left-width:var(--stroke2)}
.lock_EMU{right:50%;left:auto}
.hint_Wu1{left:20rem;right:auto}
.hint_Wu1.hint-right_flW{right:25rem;left:auto}
.chirper-popup_H95{margin-left:6rem;margin-right:0}
.chirper-popup-anchor_p7b{flex-direction:row-reverse}
.hint_Rv8{left:25rem;right:auto}
.emergency-radio-player_v9P.expanded_G9_{border-top-right-radius:0rem;border-top-left-radius:0rem}
.volume-slider_jT_{margin-right:4rem;margin-left:0}
.hint_enz{left:20rem;right:auto}
.hint_enz.hint-segment_rYk{left:initial;right:2rem}
.radio-player_FIM.expanded_feM{border-top-right-radius:0rem;border-top-left-radius:0rem}
.segment-field_jsn{border-left-style:solid;border-left-width:var(--stroke2);border-left-color:var(--dividerColor);border-top-right-radius:9rem;border-bottom-right-radius:9rem}
.radio-player_FIM.expanded_feM .segment-field_jsn{border-top-right-radius:0}
.segment-title_OlY{margin-left:1em;margin-right:0}
.volume-slider_daK{margin-right:4rem;margin-left:0}
.ads-label_XQP{margin-left:6rem;margin-right:0}
.button_hbJ{border-right-width:var(--stroke2);border-left-width:var(--stroke2)}
.play-pause-button_s9V{border-right-width:var(--stroke2);border-left-width:var(--stroke2)}
.hint_shY{left:14rem;right:auto}
.hint_shY.hint-segment_aVl{left:initial;right:2rem}
.hint_shY.hint-left_lOq{right:-6rem;left:auto}
.hint_shY.hint-right_Xfk{left:-6rem;right:auto}
.anchor-inner_KV5{left:16rem;right:auto}
.anchor-inner_KV5.expanded_SgP{left:calc(var(--toolbarToggleButtonSize) + 6rem);right:auto}
.legacy-interface .anchor-inner_KV5.expanded_SgP{left:52rem;right:auto}
.number-badge__VH{left:-6rem;right:auto;padding:1rem 4rem 0 4rem}
.input_JJ_,.label_mWz{border-top-right-radius:calc(.5*var(--toolbarFieldHeight));border-top-left-radius:calc(.5*var(--toolbarFieldHeight));border-bottom-right-radius:calc(.5*var(--toolbarFieldHeight));border-bottom-left-radius:calc(.5*var(--toolbarFieldHeight))}
.legacy-interface .input_JJ_,.legacy-interface .label_mWz{border-top-right-radius:var(--toolbarFieldInnerRadius);border-top-left-radius:var(--toolbarFieldInnerRadius);border-bottom-right-radius:var(--toolbarFieldInnerRadius);border-bottom-left-radius:var(--toolbarFieldInnerRadius)}
.dev-info_PVK{right:16rem;left:auto}
.icon_bCS{margin-left:5rem;margin-right:0}
.trend_IAr{margin-right:5rem;margin-left:0}
.unlimited_Dsm{margin-right:6rem;margin-left:0}
.item_XMq{border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius);border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.button_s2g{border-right-width:var(--stroke2);border-left-width:var(--stroke2)}
.city-info-field-new_rjH{border-bottom-right-radius:0;border-top-right-radius:0;border-bottom-left-radius:35rem;border-top-left-radius:35rem}
.field_OvX{margin-right:6rem;margin-left:0}
.field-new_ywR{margin-right:-30rem;margin-left:0}
.small-lock_k2N{margin-left:-115%;margin-right:0}
.hint_n9h{left:20rem;right:auto}
.feed_DDL{right:6rem;left:auto}
.progression-field_Lho{border-top-right-radius:calc(var(--toolbarFieldHeight)*.5);border-top-left-radius:calc(var(--toolbarFieldHeight)*.5);border-bottom-right-radius:calc(var(--toolbarFieldHeight)*.5);border-bottom-left-radius:calc(var(--toolbarFieldHeight)*.5);flex-direction:row-reverse}
.field_p2F{padding-right:6rem;padding-left:10rem}
.progress_NK4{right:-2rem;left:-2rem}
.feed_zoj{right:0;left:auto}
.hint_PkL{left:20rem;right:auto}
.highlight_XBc{left:2rem;right:auto}
.legacy-interface .highlight_XBc{left:4rem;right:auto}
.lock_bNk{left:3rem;right:auto}
.item-inner_R9q{right:0;left:0}
.hint_j1W{left:20rem;right:auto}
.social-menu_nHI{left:10rem;right:auto}
.left-side-menu_DLV{right:10rem;left:auto}
.bottom-new_s93{border-top-right-radius:var(--toolbarHeight)}
.bottom-inner_ZYV{padding-right:30rem;padding-left:10rem;margin-left:auto;margin-right:0;max-width:none;position:relative;right:auto}
.time-controls-new_wQe,.time-controls_TVa{flex-direction:row-reverse}
.middle_wQP{justify-content:center}
.bottom-inner_ZYV.extra-padding_z3b{padding-right:0;padding-left:10rem}
.start_hR7{padding-right:30rem;padding-left:0}
.social-menu_FHK{left:10rem;right:auto}
.left-side-menu_ZdS{right:10rem;left:auto}
.bottom-inner_cME.extra-padding_yri{padding-right:calc(16rem + 1.667em);padding-left:calc(16rem + 1.667em)}
.image_KoE{right:50%;left:auto}
.chirper_KjN{right:50%;left:auto}
.field_amr{display:flex;flex-direction:row-reverse;align-items:center;padding-top:8rem;padding-left:16rem;padding-right:16rem;padding-bottom:8rem;min-height:64rem;}
.logo_igH{right:50%;left:auto}
.description_dxc{display:flex!important;flex-direction:row-reverse!important;flex-grow:0!important;flex-shrink:1!important;flex-basis:auto!important;margin-top:20rem!important;margin-left:24rem!important;margin-right:24rem!important;margin-bottom:20rem!important;line-height:140%!important;overflow-x:hidden!important;}
.description_VKr{margin-right:calc(70rem*var(--fontScale));margin-left:calc(70rem*var(--fontScale))}
.description_VKr p{text-align:center}
.title_eSB{display:flex!important;flex-direction:row-reverse!important;font-size:var(--fontSizeXL)!important;font-weight:bold!important;line-height:120%!important;margin-top:21rem!important;margin-left:24rem!important;margin-right:24rem!important;margin-bottom:21rem!important;color:var(--menuTitleNormal)!important;overflow-x:hidden!important;overflow-y:hidden!important;}
.checkbox-container_ety{border-right-width:var(--stroke2);border-left-width:var(--stroke2)}
.checkbox-label_YsL{margin-right:calc(10rem*var(--fontScale));margin-left:0}
.checkbox_OCf{border-right-color:var(--accentColorDark);border-left-color:var(--accentColorDark)}
.divider_agt{margin-left:calc(40rem*var(--fontScale));margin-right:calc(40rem*var(--fontScale))}
.button_b9w{padding-right:calc(30rem*var(--fontScale));padding-left:calc(30rem*var(--fontScale));margin-right:calc(5rem*var(--fontScale));margin-left:calc(5rem*var(--fontScale))}
.hint_f_u{margin:-0.8335em 0 -0.8335em 6rem}
.header_LpY:first-child,.content_YuB:first-child{border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius)}
.header_LpY:last-child,.content_YuB:last-child{border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.columns_WiK{border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.header_NCs{padding-right:calc(var(--foldoutPadding)*2);padding-left:0}
.toggle_kGv{margin-left:5rem;margin-right:0}
.content_tma{padding-right:calc(var(--foldoutPadding)*2);padding-left:0}
.toggle_jev{margin-left:10rem;margin-right:0;padding-left:var(--gap2);padding-right:var(--gap2);border-right-color:var(--ifsContentTitleTextColor);border-left-color:var(--ifsContentTitleTextColor)}
.toggle_Tm5{border-right-width:var(--stroke3);border-left-width:var(--stroke3);border-right-color:var(--ifsCheckboxColor);border-left-color:var(--ifsCheckboxColor)}
.toggle_Tm5.disabled{border-right-color:var(--textColorDarkDimmest);border-left-color:var(--textColorDarkDimmest)}
.toggle_Tm5.checked{border-right-color:var(--ifsCheckboxColor);border-left-color:var(--ifsCheckboxColor)}
.header_GVY{padding-right:16rem;padding-left:16rem}
.item-right_ay5>:last-child,.item-left_Wz1>:last-child{margin-right:8rem;margin-left:0}
.item-right_ay5>:first-child,.item-left_Wz1>:first-child{margin-right:0;margin-left:0}
.item_GYF{padding-right:16rem;padding-left:16rem;text-align:right;justify-content:flex-end}
.play-button_Zaj{margin-left:10rem;margin-right:0}
.tutorial-renderer_wve{right:var(--screenPadding);left:var(--screenPadding)}
.top-right-layout_sSC{left:0;right:auto}
.bottom-left-layout_TpC{right:0;left:auto}
.center-layout_Uqg{right:0;left:0}
.above-tools-layout_jJW{right:0;left:0}
.tutorials-renderer_BtC{right:10rem;left:10rem}
.hierarchy_vuK{margin-left:-6rem;margin-right:0}
.hierarchy_vuK[class*=track-visible]{padding-left:16rem;padding-right:0}
.hierarchy_vuK>[class*=content]{padding-left:10rem!important;padding-right:0}
.item_Ksl{margin-right:calc(16rem*var(--level));margin-left:0}
.item-label_GTI{text-align:right;border-right-width:var(--stroke2);border-left-width:var(--stroke2);justify-content:flex-end}
.with-icon_Xru .arrow_wix{left:-50%;right:auto}
.bullet_B3F{margin:4rem 4rem 4rem 8rem}
.icon_kdb{margin-left:8rem;margin-right:0}
.actions_Qtv{margin-left:calc(var(--contentPaddingHorizontal)*-1);margin-right:0}
.actions_Qtv *+*{margin-right:4rem;margin-left:0}
.content_taQ{padding-left:6rem;padding-right:0}
.hierarchy-horizontal-drag-handle_hZm{left:-8rem!important;right:auto}
.button_iZC{border-right-width:var(--stroke1);border-left-width:var(--stroke1)}
.hint_WBr{right:0;left:auto}
.button_i0V+.button_i0V{margin-right:12rem;margin-left:0}
.tool-options_Cqd{right:12rem;left:auto}
.tool-layout_SqM{flex-direction:row-reverse}
.item_bZY{position:relative;width:100%}
.label_RZX{position:absolute;top:0;bottom:0;right:12rem;display:flex;align-items:center;margin:0;text-align:right}
.content_ZIz{justify-content:flex-end;margin:0;flex-direction:row-reverse}
.demand-page_X1J{flex-direction:row-reverse}
.title_bwV{text-align:right}
.label_qWr{text-align:right}
.factor_iZk{flex-direction:row-reverse}
.description_VWf{text-align:right}
.title_UOl{text-align:right}
.row_xSL{flex-direction:row-reverse}
.row_xSL>*{margin-left:0;margin-right:var(--assetMenuItemGap)}
.row_xSL>*:first-child{margin-right:0}
.toolbar_Qbd{right:0;left:0}
.editor-panel_oDZ{margin-right:10rem;margin-left:0}
.tutorials-renderer_Vfx{right:10rem;left:10rem}
.left-column_odt{margin-left:10rem;margin-right:0}
.left-column_odt [class*=search-field] input{margin-left:0;margin-right:0}
.center-column-left_oaR{padding-left:10rem;padding-right:0}
.debug-prefab-tool-panel_xQO{left:10rem;right:auto}
.column_cmR+.column_cmR{margin-right:12rem;margin-left:0}
.panel_X0A.last_ljC{border-top-left-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.line_hIW.licenses_RXV{padding-right:10%;padding-left:0}
.image_idP+.image_idP{margin-right:80rem;margin-left:0}
.content_qY6{border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius);border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.content_LhM{flex-direction:row-reverse}
.column_y44:not(.column-content_iGB){display:none}
.column_y44.column-content_iGB+.column_y44.column-content_iGB{margin-right:12rem;margin-left:0}
.content_reP{flex-direction:row-reverse}
.column_cmR:not(.column-content_eJA){display:none}
.column_cmR.column-content_eJA+.column_cmR.column-content_eJA{margin-right:12rem;margin-left:0}
.title-bar_I7O{flex-direction:row-reverse}
.title_qub{text-align:right;margin-right:0;margin-left:10rem}
.unique_Hww{text-align:right}
.construction-cost-field_I8G{justify-content:flex-start}
.scroll-content_CZt{flex-direction:row-reverse}
.preview-container_sPA{margin-right:0;margin-left:16rem}
.description_ZQn{text-align:right}
.effects_y8n{text-align:right}
.stats-row_Q3F{flex-direction:row-reverse;justify-content:flex-start}
.asset-category-tab-bar_IGA{flex-direction:row-reverse}
.items_gPf{justify-content:flex-end}
.close-button_kMj{margin-right:0;margin-left:-10rem}
.tab-icon_YCN{margin-left:0;margin-right:-10rem}
.warning-icon_z7M{margin-left:6rem;margin-right:0}
.user-switch-prompt_UJI{padding:12rem 12rem 12rem 20rem;border-bottom-right-radius:var(--panelRadius);text-align:right;justify-content:flex-end}
.avatar_MH0{margin-left:20rem;margin-right:0}
.label_deh{margin-left:12rem;margin-right:0}
.action_J_6{margin-right:8rem;margin-left:0}
.menu-ui_I8X{right:0;left:0}
.version_VJt{right:10rem;left:auto}
.corner_Uxw{left:0;right:auto}
.bp-indicator_E_n{margin-left:80rem;margin-right:0}
.user-switch-prompt_m_H+.bp-indicator_E_n{margin-left:20rem;margin-right:0}
.page_pOh{right:0;left:0}
.header_fRa{right:100rem;left:100rem}
.title_eie{margin-right:16rem;margin-left:0}
.page-content_glG{right:0;left:0}
.toggle_nf2{border-right-width:var(--stroke2);border-left-width:var(--stroke2)}
.page-button_x9U .icon_Csr{margin-left:0;margin-right:0}
.page-button_x9U.prev_pUf{margin-left:10rem;margin-right:0}
.page-button_x9U.next_ebX{margin-right:10rem;margin-left:0}
.paragraphsLeft_AkP>p{text-align:right}
.paragraphsRight_HVa>p{text-align:left}
.whats-new-panel_hJt{border-top-right-radius:var(--panelRadius);border-top-left-radius:var(--panelRadius);border-bottom-right-radius:var(--panelRadius);border-bottom-left-radius:var(--panelRadius)}
.dismiss_Z9k{left:64rem;right:auto}
.dismiss_Z9k .label_Zni{margin-right:16rem;margin-left:0}
.button_uFa{flex-direction:row-reverse}
.buttons_XOL{flex-direction:row-reverse}
.buttons_lZi{flex-direction:row-reverse}
.beta-pill_E9M{margin-left:6rem;margin-right:0}
.infoview-menu_LhU{flex-direction:row-reverse}
.pause-menu-layout_eGE{left:0;right:auto}
.pause-menu-layout_eGE.horizontal_xPW{left:10rem;right:auto;flex-direction:row-reverse}
.pause-menu-layout_eGE.horizontal_xPW>*{margin-right:6rem;margin-left:0}
.pause-menu-toggle_ewR{margin-right:6rem}
.pause-menu-layout_eGE.vertical_txi{align-items:flex-start}
.pause-menu-layout_eGE .hint_d21{margin-left:6rem;margin-right:0}
.info-menu-layout_E8i{right:10rem;left:auto;flex-direction:row-reverse}
.title-bar_Yno{flex-direction:row-reverse}
.title-bar_PF4{flex-direction:row-reverse}
.icon_OVK{margin-left:10rem;margin-right:0}
.close-button_wKK{margin-right:10rem;margin-left:0}
.header_dAd{flex-direction:row-reverse}
.type_puL{flex-direction:row-reverse}
.title_tX0{flex-direction:row-reverse}
.left-side-menu_DLV{right:10rem;left:auto}
.bottom-new_s93{border-top-right-radius:var(--toolbarHeight);border-top-left-radius:0}
.container_yy5{flex-direction:row-reverse}
.footer_itk{justify-content:center}
.rules_kTR{padding-left:0;padding-right:20rem;text-align:right}
.wrapper_wrh{display:flex;flex-direction:row-reverse}
.content_bgM{flex-direction:row-reverse}
.content_xXo{flex-direction:row-reverse}
.content_Mtn{flex-direction:row-reverse}
.menu_hb1{margin-left:12rem;margin-right:0}
.header_DFK{flex-direction:row-reverse}
.header-title_Lr3{flex-direction:row-reverse;margin-left:12rem;margin-right:0}
.tabs_BJl{flex-direction:row-reverse}
.tab_COL{margin-left:10rem;margin-right:0}
.option-page_CW8{flex-direction:row-reverse}
.info-column_uQ0{border-right-style:solid;border-right-width:var(--stroke1);border-right-color:var(--menuBorderColor1);border-left-style:none;border-left-width:0}
.footer_Q7P{flex-direction:row-reverse}
.footer_uQp{flex-direction:row-reverse}
.save-list-header_f5S{flex-direction:row-reverse;justify-content:flex-start}
.sort-label_KDJ{margin-left:12rem;margin-right:0}
.footer_uQp .row_ZqL{flex-direction:row-reverse}
.footer-button_d4A{margin-right:12rem;margin-left:0}
.sort-buttons_vQU{flex-direction:row-reverse}
.achievements-warning_Gp9{text-align:right}{flex-direction:row-reverse}
.city-info-field_kp7{flex-direction:row-reverse}
.top-new_T5w{flex-direction:row-reverse}
.start_hR7{flex-direction:row-reverse}
.end_G0e{flex-direction:row-reverse}
.bottom-wrapper_p7n{justify-content:flex-start}
.label_T__{overflow-x:hidden!important;overflow-y:hidden!important;text-overflow:ellipsis!important;white-space:nowrap!important;font-size:var(--fontSizeL)!important;display:flex!important;flex-direction:row-reverse!important;}
.info-title_a3p{display:flex!important;flex-direction:row-reverse!important;}
`;

function readStoredEnabled(): boolean {
  try {
    const stored = window.localStorage.getItem(STORAGE_KEY);
    return stored === null ? true : stored === "true";
  } catch {
    return true;
  }
}

function applyRtl(enabled: boolean) {
  const existingStyle = document.getElementById(STYLE_ID) as HTMLStyleElement | null;

  if (enabled) {
    document.documentElement.setAttribute("dir", "rtl");
    document.documentElement.setAttribute("lang", "fa");

    if (existingStyle) {
      existingStyle.textContent = RTL_CSS;
    } else {
      const style = document.createElement("style");
      style.id = STYLE_ID;
      style.textContent = RTL_CSS;
      document.head.appendChild(style);
    }
  } else {
    document.documentElement.removeAttribute("dir");
    document.documentElement.removeAttribute("lang");

    if (existingStyle) {
      existingStyle.textContent = "";
    }
  }
}

// Finds the toolbar's own direct-child wrapper around the anchor icon (not
// the icon itself), so our button can be inserted as a sibling at the same
// level and take part in the same flex row as the game's own toggle buttons.
function findAnchorWrapper(): Element | null {
  const icon = Array.from(document.querySelectorAll("img")).find((el) =>
    (el as HTMLImageElement).src.includes(ANCHOR_ICON_SRC_MATCH)
  );
  if (!icon) {
    return null;
  }

  let node: Element | null = icon;
  while (node && node.parentElement) {
    if (node.parentElement.classList.contains("end_G0e")) {
      return node;
    }
    node = node.parentElement;
  }
  return null;
}

function syncToolbarToggle(enabled: boolean, onToggle: () => void) {
  const existing = document.getElementById(TOOLBAR_TOGGLE_ID);
  if (existing) {
    existing.classList.toggle("item-selected_tAM", enabled);
    return;
  }

  const anchor = findAnchorWrapper();
  if (!anchor || !anchor.parentElement) {
    return;
  }

  const button = document.createElement("button");
  button.id = TOOLBAR_TOGGLE_ID;
  button.className =
    "button_pK3 button_ECf item_It6 item-mouse-states_Fmi item-focused_FuT toggle-states_oqB toggle-states_DTm" +
    (enabled ? " item-selected_tAM" : "");
  button.style.fontSize = "16rem";
  button.style.fontWeight = "bold";
  button.style.color = "#fff";
  button.style.marginLeft = "10rem";
  button.style.marginRight = "10rem";
  button.textContent = "ف";
  button.title = "چیدمان راست‌به‌چپ (RTL)";
  button.addEventListener("click", onToggle);

  // .end_G0e is flex-direction:row-reverse, so DOM order is visually
  // reversed — inserting before the anchor in the DOM puts the button
  // after it visually (i.e. to the right).
  anchor.parentElement.insertBefore(button, anchor);
}

function removeToolbarToggle() {
  document.getElementById(TOOLBAR_TOGGLE_ID)?.remove();
}

export const RtlLayoutComponent = () => {
  const loc = useLocalization();
  // translate() only finds this key while fa-IR is the game's active locale
  // (it comes from our own Vanilla source, merged into whichever dictionary
  // is currently selected). If the player picks another language, this goes
  // back to null and RTL must never be applied.
  const isPersianActive = loc.translate(ACTIVE_LOCALE_MARKER, null) !== null;

  const [enabled, setEnabled] = useState<boolean>(readStoredEnabled);
  const effectiveEnabled = isPersianActive && enabled;

  useEffect(() => {
    applyRtl(effectiveEnabled);

    try {
      window.localStorage.setItem(STORAGE_KEY, enabled ? "true" : "false");
    } catch {
      // ignore storage errors
    }
  }, [effectiveEnabled, enabled]);

  const enabledRef = useRef(effectiveEnabled);
  enabledRef.current = effectiveEnabled;

  // Runs once: inserts the toolbar button and keeps re-inserting it if the
  // toolbar remounts. Reads enabledRef instead of `enabled` directly so this
  // effect doesn't need to restart (and tear down/recreate the button) every
  // time the user toggles RTL — that's handled by the effect below instead.
  useEffect(() => {
    if (!isPersianActive) {
      removeToolbarToggle();
      return;
    }

    const toggle = () => setEnabled((prev) => !prev);
    const trySync = () => syncToolbarToggle(enabledRef.current, toggle);

    trySync();
    const observer = new MutationObserver(trySync);
    observer.observe(document.body, { childList: true, subtree: true });

    return () => {
      observer.disconnect();
      removeToolbarToggle();
    };
  }, [isPersianActive]);

  useEffect(() => {
    document.getElementById(TOOLBAR_TOGGLE_ID)?.classList.toggle("item-selected_tAM", effectiveEnabled);
  }, [effectiveEnabled]);

  return null;
};
